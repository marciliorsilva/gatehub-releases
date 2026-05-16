import { useState, useRef, useEffect } from 'react';
import { CreditCard, Search, CheckCircle, AlertCircle, ArrowLeft, Loader2 } from 'lucide-react';
import { comandaService, type CartaoDisponivel } from '../services/comandaService';
import { logger } from '../../../shared/services/loggerService';

interface AbrirPorCartaoProps {
  usuarioId: number;
  onSuccess: (resultado: { usoId: number; mensagem: string }) => void;
  onError: (erro: string) => void;
  onVoltar: () => void;
}

/**
 * Fluxo de abertura de comanda por Cartão Físico
 * Permite buscar por número ou código de barras
 */
export function AbrirPorCartao({ usuarioId, onSuccess, onError, onVoltar }: AbrirPorCartaoProps) {
  const [modo, setModo] = useState<'busca' | 'lista'>('busca');
  const [numeroCartao, setNumeroCartao] = useState('');
  const [cartoes, setCartoes] = useState<CartaoDisponivel[]>([]);
  const [loading, setLoading] = useState(false);
  const [carregandoLista, setCarregandoLista] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);

  // Focar no input ao montar
  useEffect(() => {
    inputRef.current?.focus();
  }, []);

  // Carregar lista de cartões disponíveis
  const carregarCartoes = async () => {
    try {
      setCarregandoLista(true);
      const lista = await comandaService.listarCartoesDisponiveis();
      setCartoes(lista);
    } catch (error: any) {
      logger.error('Erro ao carregar cartões', 'AbrirPorCartao', error instanceof Error ? error : undefined);
    } finally {
      setCarregandoLista(false);
    }
  };

  // Carregar ao alternar para modo lista
  useEffect(() => {
    if (modo === 'lista' && cartoes.length === 0) {
      carregarCartoes();
    }
  }, [modo]);

  // Abrir comanda por número
  const handleAbrirPorNumero = async () => {
    const numero = parseInt(numeroCartao);
    
    if (isNaN(numero) || numero < 0 || numero > 999) {
      onError('Número do cartão inválido (0-999)');
      return;
    }

    try {
      setLoading(true);
      const resultado = await comandaService.abrirPorCartao(numero, usuarioId);
      onSuccess({ usoId: resultado.usoId, mensagem: resultado.mensagem });
    } catch (error: any) {
      onError(error.message || 'Erro ao abrir comanda');
    } finally {
      setLoading(false);
    }
  };

  // Abrir comanda selecionando da lista
  const handleSelecionarCartao = async (cartao: CartaoDisponivel) => {
    try {
      setLoading(true);
      const resultado = await comandaService.abrirPorCartao(cartao.numeroCartao, usuarioId);
      onSuccess({ usoId: resultado.usoId, mensagem: resultado.mensagem });
    } catch (error: any) {
      onError(error.message || 'Erro ao abrir comanda');
    } finally {
      setLoading(false);
    }
  };

  // Lidar com tecla Enter
  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && numeroCartao) {
      handleAbrirPorNumero();
    }
  };

  return (
    <div className="fixed inset-0 bg-black/50 backdrop-blur-sm flex items-center justify-center z-50 p-4 animate-fade-in">
      <div className="bg-white rounded-2xl max-w-lg w-full shadow-2xl animate-scale-in overflow-hidden">
        {/* Header */}
        <div className="px-6 py-5 border-b border-gray-100 bg-gradient-to-r from-primary-50 to-white">
          <div className="flex items-center gap-4">
            <div className="w-12 h-12 rounded-xl bg-primary-100 flex items-center justify-center">
              <CreditCard className="w-6 h-6 text-primary-600" />
            </div>
            <div>
              <h2 className="text-xl font-bold text-gray-800">Abrir por Cartão</h2>
              <p className="text-sm text-gray-500">Digite o número ou selecione da lista</p>
            </div>
          </div>
        </div>

        {/* Tabs de modo */}
        <div className="flex border-b border-gray-200">
          <button
            onClick={() => setModo('busca')}
            className={`flex-1 py-3 px-4 text-sm font-medium transition-colors ${
              modo === 'busca'
                ? 'text-primary-600 border-b-2 border-primary-500 bg-primary-50/50'
                : 'text-gray-500 hover:text-gray-700 hover:bg-gray-50'
            }`}
          >
            <Search className="w-4 h-4 inline mr-2" />
            Digitar Número
          </button>
          <button
            onClick={() => setModo('lista')}
            className={`flex-1 py-3 px-4 text-sm font-medium transition-colors ${
              modo === 'lista'
                ? 'text-primary-600 border-b-2 border-primary-500 bg-primary-50/50'
                : 'text-gray-500 hover:text-gray-700 hover:bg-gray-50'
            }`}
          >
            <CreditCard className="w-4 h-4 inline mr-2" />
            Selecionar da Lista
          </button>
        </div>

        {/* Conteúdo */}
        <div className="p-6">
          {modo === 'busca' ? (
            <div className="space-y-4">
              {/* Input de número */}
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-2">
                  Número do Cartão
                </label>
                <div className="relative">
                  <span className="absolute left-4 top-1/2 -translate-y-1/2 text-2xl font-bold text-gray-300">
                    #
                  </span>
                  <input
                    ref={inputRef}
                    type="text"
                    inputMode="numeric"
                    placeholder="000"
                    value={numeroCartao}
                    onChange={(e) => {
                      const value = e.target.value.replace(/\D/g, '').slice(0, 3);
                      setNumeroCartao(value);
                    }}
                    onKeyDown={handleKeyDown}
                    className="w-full pl-12 pr-4 py-4 text-3xl font-bold text-center border border-gray-300 rounded-xl 
                             focus:outline-none focus:ring-2 focus:ring-primary-500 focus:border-transparent
                             tracking-widest"
                    disabled={loading}
                  />
                </div>
                <p className="mt-2 text-xs text-gray-500 text-center">
                  Digite o número impresso no cartão (0 a 999)
                </p>
              </div>

              {/* Botão de confirmar */}
              <button
                onClick={handleAbrirPorNumero}
                disabled={!numeroCartao || loading}
                className="w-full py-4 bg-primary-500 text-white font-semibold rounded-xl
                         hover:bg-primary-600 disabled:opacity-50 disabled:cursor-not-allowed
                         transition-colors flex items-center justify-center gap-2"
              >
                {loading ? (
                  <>
                    <Loader2 className="w-5 h-5 animate-spin" />
                    Abrindo...
                  </>
                ) : (
                  <>
                    <CheckCircle className="w-5 h-5" />
                    Abrir Comanda
                  </>
                )}
              </button>
            </div>
          ) : (
            <div className="space-y-4">
              {carregandoLista ? (
                <div className="flex items-center justify-center py-8">
                  <Loader2 className="w-8 h-8 animate-spin text-primary-500" />
                </div>
              ) : cartoes.length === 0 ? (
                <div className="text-center py-8">
                  <AlertCircle className="w-12 h-12 mx-auto text-gray-300 mb-3" />
                  <p className="text-gray-500">Nenhum cartão disponível</p>
                  <p className="text-sm text-gray-400">Todos os cartões estão em uso</p>
                </div>
              ) : (
                <div className="max-h-80 overflow-y-auto space-y-2">
                  {cartoes.map((cartao) => (
                    <button
                      key={cartao.id}
                      onClick={() => handleSelecionarCartao(cartao)}
                      disabled={loading}
                      className="w-full p-4 border border-gray-200 rounded-xl hover:border-primary-300 
                               hover:bg-primary-50 transition-all flex items-center justify-between
                               disabled:opacity-50 disabled:cursor-not-allowed group"
                    >
                      <div className="flex items-center gap-4">
                        <div className="w-12 h-12 bg-primary-100 rounded-lg flex items-center justify-center
                                      group-hover:bg-primary-200 transition-colors">
                          <span className="text-lg font-bold text-primary-600">
                            #{String(cartao.numeroCartao).padStart(3, '0')}
                          </span>
                        </div>
                        <div className="text-left">
                          <p className="font-medium text-gray-800">
                            Cartão {String(cartao.numeroCartao).padStart(3, '0')}
                          </p>
                          <p className="text-xs text-gray-500">{cartao.codigoBarras}</p>
                        </div>
                      </div>
                      <CheckCircle className="w-5 h-5 text-gray-300 group-hover:text-primary-500 transition-colors" />
                    </button>
                  ))}
                </div>
              )}
            </div>
          )}
        </div>

        {/* Footer */}
        <div className="px-6 py-4 border-t border-gray-100 bg-gray-50 flex justify-between">
          <button
            onClick={onVoltar}
            disabled={loading}
            className="flex items-center gap-2 px-4 py-2 text-gray-600 hover:text-gray-800 
                     hover:bg-gray-100 rounded-lg transition-colors disabled:opacity-50"
          >
            <ArrowLeft className="w-4 h-4" />
            Voltar
          </button>
        </div>
      </div>
    </div>
  );
}
