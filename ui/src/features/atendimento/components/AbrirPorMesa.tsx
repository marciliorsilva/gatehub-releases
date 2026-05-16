import { useState, useRef, useEffect } from 'react';
import { Grid3X3, Search, CheckCircle, AlertCircle, ArrowLeft, Loader2, MapPin, Users } from 'lucide-react';
import { comandaService, type MesaDisponivel } from '../services/comandaService';
import { logger } from '../../../shared/services/loggerService';

interface AbrirPorMesaProps {
  usuarioId: number;
  onSuccess: (resultado: { usoId: number; mensagem: string }) => void;
  onError: (erro: string) => void;
  onVoltar: () => void;
}

/**
 * Fluxo de abertura de comanda por Mesa
 * Permite buscar por número ou selecionar da lista
 */
export function AbrirPorMesa({ usuarioId, onSuccess, onError, onVoltar }: AbrirPorMesaProps) {
  const [modo, setModo] = useState<'busca' | 'lista'>('lista');
  const [numeroMesa, setNumeroMesa] = useState('');
  const [mesas, setMesas] = useState<MesaDisponivel[]>([]);
  const [loading, setLoading] = useState(false);
  const [carregandoLista, setCarregandoLista] = useState(false);
  const [setorFiltro, setSetorFiltro] = useState<string | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  // Carregar mesas ao montar
  useEffect(() => {
    carregarMesas();
  }, []);

  // Focar no input quando alternar para modo busca
  useEffect(() => {
    if (modo === 'busca') {
      inputRef.current?.focus();
    }
  }, [modo]);

  // Carregar lista de mesas disponíveis
  const carregarMesas = async () => {
    try {
      setCarregandoLista(true);
      const lista = await comandaService.listarMesasDisponiveis();
      setMesas(lista);
    } catch (error: any) {
      logger.error('Erro ao carregar mesas', 'AbrirPorMesa', error instanceof Error ? error : undefined);
    } finally {
      setCarregandoLista(false);
    }
  };

  // Obter setores únicos
  const setores = [...new Set(mesas.map(m => m.setor).filter(Boolean))] as string[];

  // Filtrar mesas por setor
  const mesasFiltradas = setorFiltro 
    ? mesas.filter(m => m.setor === setorFiltro)
    : mesas;

  // Abrir comanda por número
  const handleAbrirPorNumero = async () => {
    const numero = parseInt(numeroMesa);
    
    if (isNaN(numero) || numero < 0 || numero > 999) {
      onError('Número da mesa inválido (0-999)');
      return;
    }

    try {
      setLoading(true);
      const resultado = await comandaService.abrirPorMesa(numero, usuarioId);
      onSuccess({ usoId: resultado.usoId, mensagem: resultado.mensagem });
    } catch (error: any) {
      onError(error.message || 'Erro ao abrir comanda');
    } finally {
      setLoading(false);
    }
  };

  // Abrir comanda selecionando da lista
  const handleSelecionarMesa = async (mesa: MesaDisponivel) => {
    try {
      setLoading(true);
      const resultado = await comandaService.abrirPorMesa(mesa.numeroMesa, usuarioId);
      onSuccess({ usoId: resultado.usoId, mensagem: resultado.mensagem });
    } catch (error: any) {
      onError(error.message || 'Erro ao abrir comanda');
    } finally {
      setLoading(false);
    }
  };

  // Lidar com tecla Enter
  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && numeroMesa) {
      handleAbrirPorNumero();
    }
  };

  return (
    <div className="fixed inset-0 bg-black/50 backdrop-blur-sm flex items-center justify-center z-50 p-4 animate-fade-in">
      <div className="bg-white rounded-2xl max-w-2xl w-full shadow-2xl animate-scale-in overflow-hidden">
        {/* Header */}
        <div className="px-6 py-5 border-b border-gray-100 bg-gradient-to-r from-success-50 to-white">
          <div className="flex items-center gap-4">
            <div className="w-12 h-12 rounded-xl bg-success-100 flex items-center justify-center">
              <Grid3X3 className="w-6 h-6 text-success-600" />
            </div>
            <div>
              <h2 className="text-xl font-bold text-gray-800">Abrir por Mesa</h2>
              <p className="text-sm text-gray-500">Selecione uma mesa disponível</p>
            </div>
          </div>
        </div>

        {/* Tabs de modo */}
        <div className="flex border-b border-gray-200">
          <button
            onClick={() => setModo('lista')}
            className={`flex-1 py-3 px-4 text-sm font-medium transition-colors ${
              modo === 'lista'
                ? 'text-success-600 border-b-2 border-success-500 bg-success-50/50'
                : 'text-gray-500 hover:text-gray-700 hover:bg-gray-50'
            }`}
          >
            <Grid3X3 className="w-4 h-4 inline mr-2" />
            Selecionar Mesa
          </button>
          <button
            onClick={() => setModo('busca')}
            className={`flex-1 py-3 px-4 text-sm font-medium transition-colors ${
              modo === 'busca'
                ? 'text-success-600 border-b-2 border-success-500 bg-success-50/50'
                : 'text-gray-500 hover:text-gray-700 hover:bg-gray-50'
            }`}
          >
            <Search className="w-4 h-4 inline mr-2" />
            Digitar Número
          </button>
        </div>

        {/* Conteúdo */}
        <div className="p-6">
          {modo === 'busca' ? (
            <div className="space-y-4">
              {/* Input de número */}
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-2">
                  Número da Mesa
                </label>
                <div className="relative">
                  <Grid3X3 className="absolute left-4 top-1/2 -translate-y-1/2 w-6 h-6 text-gray-300" />
                  <input
                    ref={inputRef}
                    type="text"
                    inputMode="numeric"
                    placeholder="Digite o número"
                    value={numeroMesa}
                    onChange={(e) => {
                      const value = e.target.value.replace(/\D/g, '').slice(0, 3);
                      setNumeroMesa(value);
                    }}
                    onKeyDown={handleKeyDown}
                    className="w-full pl-14 pr-4 py-4 text-2xl font-bold text-center border border-gray-300 rounded-xl 
                             focus:outline-none focus:ring-2 focus:ring-success-500 focus:border-transparent"
                    disabled={loading}
                  />
                </div>
              </div>

              {/* Botão de confirmar */}
              <button
                onClick={handleAbrirPorNumero}
                disabled={!numeroMesa || loading}
                className="w-full py-4 bg-success-500 text-white font-semibold rounded-xl
                         hover:bg-success-600 disabled:opacity-50 disabled:cursor-not-allowed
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
              {/* Filtro por setor */}
              {setores.length > 0 && (
                <div className="flex gap-2 flex-wrap">
                  <button
                    onClick={() => setSetorFiltro(null)}
                    className={`px-3 py-1.5 text-sm rounded-full transition-colors ${
                      !setorFiltro 
                        ? 'bg-success-500 text-white' 
                        : 'bg-gray-100 text-gray-600 hover:bg-gray-200'
                    }`}
                  >
                    Todos
                  </button>
                  {setores.map((setor) => (
                    <button
                      key={setor}
                      onClick={() => setSetorFiltro(setor)}
                      className={`px-3 py-1.5 text-sm rounded-full transition-colors flex items-center gap-1 ${
                        setorFiltro === setor 
                          ? 'bg-success-500 text-white' 
                          : 'bg-gray-100 text-gray-600 hover:bg-gray-200'
                      }`}
                    >
                      <MapPin className="w-3 h-3" />
                      {setor}
                    </button>
                  ))}
                </div>
              )}

              {carregandoLista ? (
                <div className="flex items-center justify-center py-8">
                  <Loader2 className="w-8 h-8 animate-spin text-success-500" />
                </div>
              ) : mesasFiltradas.length === 0 ? (
                <div className="text-center py-8">
                  <AlertCircle className="w-12 h-12 mx-auto text-gray-300 mb-3" />
                  <p className="text-gray-500">Nenhuma mesa disponível</p>
                  <p className="text-sm text-gray-400">Todas as mesas estão ocupadas</p>
                </div>
              ) : (
                <div className="grid grid-cols-2 md:grid-cols-3 gap-3 max-h-80 overflow-y-auto">
                  {mesasFiltradas.map((mesa) => (
                    <button
                      key={mesa.id}
                      onClick={() => handleSelecionarMesa(mesa)}
                      disabled={loading}
                      className="p-4 border border-gray-200 rounded-xl hover:border-success-300 
                               hover:bg-success-50 transition-all 
                               disabled:opacity-50 disabled:cursor-not-allowed group text-left"
                    >
                      <div className="flex items-center justify-between mb-2">
                        <span className="text-xl font-bold text-gray-800 group-hover:text-success-600">
                          {mesa.identificador}
                        </span>
                        <CheckCircle className="w-4 h-4 text-gray-300 group-hover:text-success-500 transition-colors" />
                      </div>
                      
                      <div className="flex items-center gap-2 text-xs text-gray-500">
                        <Users className="w-3 h-3" />
                        <span>{mesa.capacidade} pessoas</span>
                      </div>
                      
                      {mesa.setor && (
                        <div className="flex items-center gap-1 text-xs text-gray-400 mt-1">
                          <MapPin className="w-3 h-3" />
                          <span>{mesa.setor}</span>
                        </div>
                      )}
                    </button>
                  ))}
                </div>
              )}
            </div>
          )}
        </div>

        {/* Footer */}
        <div className="px-6 py-4 border-t border-gray-100 bg-gray-50 flex justify-between items-center">
          <button
            onClick={onVoltar}
            disabled={loading}
            className="flex items-center gap-2 px-4 py-2 text-gray-600 hover:text-gray-800 
                     hover:bg-gray-100 rounded-lg transition-colors disabled:opacity-50"
          >
            <ArrowLeft className="w-4 h-4" />
            Voltar
          </button>
          
          {modo === 'lista' && (
            <span className="text-sm text-gray-500">
              {mesasFiltradas.length} mesa(s) disponível(is)
            </span>
          )}
        </div>
      </div>
    </div>
  );
}
