import { useState, useEffect } from 'react';
import { CreditCard, Grid3X3, QrCode, RefreshCw, ChevronDown, ChevronUp, Clock, User, DollarSign } from 'lucide-react';
import { comandaService, type CartaoDisponivel, type MesaDisponivel, type CartaoEmUso } from '../services/comandaService';
import { logger } from '../../../shared/services/loggerService';

export type ModoVisualizacao = 'cartao' | 'mesa' | 'qrcode';

interface SeletorOrigemProps {
  modoAtivo: ModoVisualizacao | null;
  onModoChange: (modo: ModoVisualizacao) => void;
  terminal: 'entrada' | 'saida';
}

export function SeletorOrigemCentralizado({ modoAtivo, onModoChange, terminal }: SeletorOrigemProps) {
  const opcoes = [
    { id: 'cartao' as ModoVisualizacao, label: 'Cartao', icon: CreditCard, description: terminal === 'entrada' ? 'Abrir por cartao fisico' : 'Fechar por cartao fisico', color: 'bg-blue-500' },
    { id: 'mesa' as ModoVisualizacao, label: 'Mesa', icon: Grid3X3, description: terminal === 'entrada' ? 'Abrir por mesa' : 'Fechar por mesa', color: 'bg-green-500' },
    { id: 'qrcode' as ModoVisualizacao, label: 'QR Code', icon: QrCode, description: terminal === 'entrada' ? 'Gerar QR Code' : 'Fechar por QR Code', color: 'bg-purple-500' }
  ];

  return (
    <div className="grid grid-cols-3 gap-6 max-w-2xl">
      {opcoes.map((opcao) => {
        const Icon = opcao.icon;
        const isActive = modoAtivo === opcao.id;
        return (
          <button key={opcao.id} onClick={() => onModoChange(opcao.id)} className={isActive ? 'flex flex-col items-center justify-center p-6 rounded-2xl transition-all duration-200 border-2 border-primary-500 bg-primary-50 shadow-lg scale-105' : 'flex flex-col items-center justify-center p-6 rounded-2xl transition-all duration-200 border-2 border-gray-200 bg-white hover:border-gray-300 hover:shadow-md'}>
            <div className={isActive ? 'w-16 h-16 rounded-xl flex items-center justify-center mb-3 ' + opcao.color : 'w-16 h-16 rounded-xl flex items-center justify-center mb-3 bg-gray-100'}>
              <Icon className={isActive ? 'w-8 h-8 text-white' : 'w-8 h-8 text-gray-500'} />
            </div>
            <span className={isActive ? 'font-semibold text-primary-700' : 'font-semibold text-gray-700'}>{opcao.label}</span>
            <span className="text-xs text-gray-500 mt-1 text-center">{opcao.description}</span>
          </button>
        );
      })}
    </div>
  );
}

interface ListaCartoesProps {
  onCartaoSelecionado: (cartao: CartaoDisponivel) => void;
  usuarioId: number;
}

export function ListaCartoes({ onCartaoSelecionado, usuarioId }: ListaCartoesProps) {
  const [cartoes, setCartoes] = useState<CartaoDisponivel[]>([]);
  const [cartoesEmUso, setCartoesEmUso] = useState<CartaoEmUso[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadingEmUso, setLoadingEmUso] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [mostrarBloqueados, setMostrarBloqueados] = useState(true);

  const loadCartoes = async () => {
    try {
      setLoading(true);
      setError(null);
      const data = await comandaService.listarCartoesDisponiveis();
      setCartoes(data);
    } catch (err) {
      setError('Erro ao carregar cartoes');
      logger.error('Erro ao carregar cartões disponíveis', 'SeletorOrigemCentralizado', err instanceof Error ? err : undefined);
    } finally {
      setLoading(false);
    }
  };

  const loadCartoesEmUso = async () => {
    try {
      setLoadingEmUso(true);
      const data = await comandaService.listarCartoesEmUso();
      setCartoesEmUso(data);
    } catch (err) {
      logger.error('Erro ao carregar cartões em uso', 'SeletorOrigemCentralizado', err instanceof Error ? err : undefined);
    } finally {
      setLoadingEmUso(false);
    }
  };

  useEffect(() => {
    loadCartoes();
    loadCartoesEmUso();
  }, []);

  const formatarTempo = (minutos: number): string => {
    if (minutos < 60) return minutos + 'min';
    const horas = Math.floor(minutos / 60);
    const mins = minutos % 60;
    return mins > 0 ? horas + 'h ' + mins + 'min' : horas + 'h';
  };

  const getCorTempo = (minutos: number): string => {
    if (minutos < 30) return 'text-green-600 bg-green-100';
    if (minutos < 60) return 'text-yellow-600 bg-yellow-100';
    if (minutos < 120) return 'text-orange-600 bg-orange-100';
    return 'text-red-600 bg-red-100';
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center py-12">
        <RefreshCw className="w-8 h-8 text-primary-500 animate-spin" />
        <span className="ml-3 text-gray-600">Carregando cartoes...</span>
      </div>
    );
  }

  if (error) {
    return (
      <div className="text-center py-12">
        <p className="text-red-600 mb-4">{error}</p>
        <button onClick={loadCartoes} className="px-4 py-2 bg-primary-500 text-white rounded-lg hover:bg-primary-600">Tentar novamente</button>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      {cartoesEmUso.length > 0 && (
        <div className="bg-amber-50 border border-amber-200 rounded-xl overflow-hidden">
          <button onClick={() => setMostrarBloqueados(!mostrarBloqueados)} className="w-full flex items-center justify-between p-4 hover:bg-amber-100 transition-colors">
            <div className="flex items-center gap-3">
              <div className="w-10 h-10 bg-amber-500 rounded-lg flex items-center justify-center"><Clock className="w-5 h-5 text-white" /></div>
              <div className="text-left">
                <h3 className="font-semibold text-amber-800">Comandas Bloqueadas</h3>
                <p className="text-sm text-amber-600">{cartoesEmUso.length} cartoes em uso</p>
              </div>
            </div>
            <div className="flex items-center gap-2">
              <button onClick={(e) => { e.stopPropagation(); loadCartoesEmUso(); }} className="p-2 hover:bg-amber-200 rounded-lg transition-colors" title="Atualizar lista">
                <RefreshCw className={loadingEmUso ? 'w-4 h-4 text-amber-700 animate-spin' : 'w-4 h-4 text-amber-700'} />
              </button>
              {mostrarBloqueados ? <ChevronUp className="w-5 h-5 text-amber-700" /> : <ChevronDown className="w-5 h-5 text-amber-700" />}
            </div>
          </button>
          {mostrarBloqueados && (
            <div className="border-t border-amber-200 divide-y divide-amber-100">
              {cartoesEmUso.map((cartao) => (
                <div key={cartao.id} className="flex items-center justify-between p-4 hover:bg-amber-100/50 transition-colors">
                  <div className="flex items-center gap-4">
                    <div className="w-12 h-12 bg-amber-200 rounded-lg flex items-center justify-center"><CreditCard className="w-6 h-6 text-amber-700" /></div>
                    <div>
                      <p className="font-bold text-amber-900">Cartao #{String(cartao.numeroCartao).padStart(3, '0')}</p>
                      {cartao.bloqueadoPor && (<div className="flex items-center gap-1 text-sm text-amber-700"><User className="w-3 h-3" /><span>{cartao.bloqueadoPor}</span></div>)}
                    </div>
                  </div>
                  <div className="flex items-center gap-4">
                    {cartao.valorConsumo > 0 && (<div className="flex items-center gap-1 px-3 py-1 bg-green-100 rounded-full"><DollarSign className="w-3 h-3 text-green-600" /><span className="text-sm font-medium text-green-700">R$ {cartao.valorConsumo.toFixed(2)}</span></div>)}
                    <div className={'flex items-center gap-1 px-3 py-1 rounded-full ' + getCorTempo(cartao.tempoEmUsoMinutos)}><Clock className="w-3 h-3" /><span className="text-sm font-medium">{formatarTempo(cartao.tempoEmUsoMinutos)}</span></div>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      )}
      <div>
        <div className="flex items-center justify-between mb-4">
          <h3 className="text-lg font-semibold text-gray-800">Cartoes Disponiveis ({cartoes.length})</h3>
          <button onClick={loadCartoes} className="p-2 hover:bg-gray-100 rounded-lg transition-colors" title="Atualizar lista">
            <RefreshCw className={loading ? 'w-5 h-5 text-gray-500 animate-spin' : 'w-5 h-5 text-gray-500'} />
          </button>
        </div>
        {cartoes.length === 0 ? (
          <div className="text-center py-12 bg-gray-50 rounded-xl"><CreditCard className="w-12 h-12 text-gray-300 mx-auto mb-3" /><p className="text-gray-500">Nenhum cartao disponivel</p></div>
        ) : (
          <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-5 gap-4">
            {cartoes.map((cartao) => (
              <button key={cartao.id} onClick={() => onCartaoSelecionado(cartao)} className="flex flex-col items-center justify-center p-4 rounded-xl bg-white border-2 border-gray-200 hover:border-primary-500 hover:shadow-lg transition-all duration-200 group">
                <div className="w-12 h-12 bg-blue-100 rounded-lg flex items-center justify-center mb-2 group-hover:bg-blue-500 transition-colors"><CreditCard className="w-6 h-6 text-blue-600 group-hover:text-white transition-colors" /></div>
                <span className="font-bold text-gray-800">#{String(cartao.numeroCartao).padStart(3, '0')}</span>
                {cartao.descricao && <span className="text-xs text-gray-500 mt-1 truncate max-w-full">{cartao.descricao}</span>}
              </button>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

interface ListaMesasProps {
  onMesaSelecionada: (mesa: MesaDisponivel) => void;
  usuarioId: number;
}

export function ListaMesas({ onMesaSelecionada, usuarioId }: ListaMesasProps) {
  const [mesas, setMesas] = useState<MesaDisponivel[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadMesas = async () => {
    try {
      setLoading(true);
      setError(null);
      const data = await comandaService.listarMesasDisponiveis();
      setMesas(data);
    } catch (err) {
      setError('Erro ao carregar mesas');
      logger.error('Erro ao carregar mesas disponíveis', 'SeletorOrigemCentralizado', err instanceof Error ? err : undefined);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { loadMesas(); }, []);

  if (loading) {
    return (<div className="flex items-center justify-center py-12"><RefreshCw className="w-8 h-8 text-primary-500 animate-spin" /><span className="ml-3 text-gray-600">Carregando mesas...</span></div>);
  }

  if (error) {
    return (<div className="text-center py-12"><p className="text-red-600 mb-4">{error}</p><button onClick={loadMesas} className="px-4 py-2 bg-primary-500 text-white rounded-lg hover:bg-primary-600">Tentar novamente</button></div>);
  }

  return (
    <div>
      <div className="flex items-center justify-between mb-4">
        <h3 className="text-lg font-semibold text-gray-800">Mesas Disponiveis ({mesas.length})</h3>
        <button onClick={loadMesas} className="p-2 hover:bg-gray-100 rounded-lg transition-colors" title="Atualizar lista">
          <RefreshCw className={loading ? 'w-5 h-5 text-gray-500 animate-spin' : 'w-5 h-5 text-gray-500'} />
        </button>
      </div>
      {mesas.length === 0 ? (
        <div className="text-center py-12 bg-gray-50 rounded-xl"><Grid3X3 className="w-12 h-12 text-gray-300 mx-auto mb-3" /><p className="text-gray-500">Nenhuma mesa disponivel</p></div>
      ) : (
        <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-5 gap-4">
          {mesas.map((mesa) => (
            <button key={mesa.id} onClick={() => onMesaSelecionada(mesa)} className="flex flex-col items-center justify-center p-4 rounded-xl bg-white border-2 border-gray-200 hover:border-primary-500 hover:shadow-lg transition-all duration-200 group">
              <div className="w-12 h-12 bg-green-100 rounded-lg flex items-center justify-center mb-2 group-hover:bg-green-500 transition-colors"><Grid3X3 className="w-6 h-6 text-green-600 group-hover:text-white transition-colors" /></div>
              <span className="font-bold text-gray-800">Mesa {mesa.numeroMesa}</span>
              {mesa.setor && <span className="text-xs text-gray-500 mt-1">{mesa.setor}</span>}
              <span className="text-xs text-gray-400 mt-1">{mesa.capacidade} lugares</span>
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
