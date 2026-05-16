import { useState, useEffect, useRef, useCallback } from 'react';
import { logger } from '../../../shared/services/loggerService';
import {
  CheckCircle,
  Clock,
  CreditCard,
  RefreshCw,
  Lock,
  Unlock,
  AlertCircle,
  Filter
} from 'lucide-react';
import { comandaService, type Comanda, type CartaoEmUso } from '../services/comandaService';
import { useAuth } from '../../../app/contexts/AuthContext';
import { TerminalFooterAtalhos } from '../../terminais/components/TerminalComponents';
import { ConfirmDialog } from '../../admin/components/AdminComponents';
import { realtimeStore } from '../../realtime';
// import { useAlertasComandas, PainelResumoAlertas } from '../shared/SistemaAlertas'; // Alertas desativados temporariamente
// import { DetalheComandaLiberacao } from './DetalheComandaLiberacao'; // Tela de valor desativada

// Tipo de menu - apenas cartão ativo
type MenuOpcao = 'cartao';

// Tipo de filtro de status
type FiltroStatus = 'TODAS' | 'BLOQUEADA' | 'LIBERADA';
type OrdenacaoComandas = 'numero-asc' | 'numero-desc' | 'tempo-asc' | 'tempo-desc';

/**
 * Tela de Liberação de Comandas - Terminal de SAÍDA
 * Layout com menu lateral e conteúdo principal
 */
export function LiberacaoComandas() {
  const { user } = useAuth();
  const [comandas, setComandas] = useState<Comanda[]>([]);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  // Menu ativo - cartão pré-selecionado
  const [menuAtivo, setMenuAtivo] = useState<MenuOpcao>('cartao');

  // Estado para cartões em uso (bloqueados)
  const [cartoesEmUso, setCartoesEmUso] = useState<CartaoEmUso[]>([]);
  const [loadingCartoes, setLoadingCartoes] = useState(false);
  const [totalBloqueadas, setTotalBloqueadas] = useState(0);
  const [totalLiberadas, setTotalLiberadas] = useState(0);
  const [cartaoParaLiberar, setCartaoParaLiberar] = useState<CartaoEmUso | null>(null);

  // Filtro de status na listagem
  const [filtroStatus, setFiltroStatus] = useState<FiltroStatus>('BLOQUEADA');
  const [ordenacao, setOrdenacao] = useState<OrdenacaoComandas>('tempo-desc');

  // Estado do input de cartão
  const [numeroCartao, setNumeroCartao] = useState('');
  const inputRef = useRef<HTMLInputElement>(null);
  const loadingCartoesRef = useRef(false);
  // Tick para forçar re-render e atualizar tempo dos cartões em uso
  const [, setTick] = useState(0);

  // Comanda selecionada - desativado (liberação direta)
  // const [comandaSelecionada, setComandaSelecionada] = useState<Comanda | null>(null);

  // Carregar dados iniciais + iniciar contador de tempo
  useEffect(() => {
    loadComandas();
    loadCartoesEmUso();
    const tick = setInterval(() => setTick(t => t + 1), 60000);
    return () => clearInterval(tick);
  }, []);

  // Focar no input quando cartão estiver selecionado
  useEffect(() => {
    if (menuAtivo === 'cartao' && inputRef.current) {
      inputRef.current.focus();
    }
  }, [menuAtivo]);

  const loadComandas = async () => {
    try {
      const data = await comandaService.listComandas();
      // Filtrar apenas BLOQUEADAS
      const bloqueadas = data.filter(c => c.statusAtual === 'BLOQUEADA');
      setComandas(bloqueadas);
    } catch (error) {
      logger.error('Erro ao carregar comandas', 'LiberacaoComandas', error instanceof Error ? error : undefined);
    }
  };

  const loadCartoesEmUso = useCallback(async () => {
    if (loadingCartoesRef.current) return;
    loadingCartoesRef.current = true;
    try {
      setLoadingCartoes(true);
      const data = await comandaService.listarTodasComandas();
      setCartoesEmUso(data.comandas);
      setTotalBloqueadas(data.bloqueadas);
      setTotalLiberadas(data.liberadas);
    } catch (error) {
      logger.error('Erro ao carregar comandas', 'LiberacaoComandas', error instanceof Error ? error : undefined);
    } finally {
      setLoadingCartoes(false);
      loadingCartoesRef.current = false;
    }
  }, []);

  // Atualiza item na lista quando outra estação altera uma comanda via realtime
  useEffect(() => {
    return realtimeStore.onComandaEvent(payload => {
      if (payload.numeroComanda <= 0) {
        loadCartoesEmUso();
        return;
      }
      setCartoesEmUso(prev => {
        const updated = prev.map(c =>
          c.numeroCartao === payload.numeroComanda
            ? { ...c, status: payload.newStatus as CartaoEmUso['status'] }
            : c
        );
        setTotalBloqueadas(updated.filter(c => c.status === 'BLOQUEADA').length);
        setTotalLiberadas(updated.filter(c => c.status === 'LIBERADA').length);
        return updated;
      });
    });
  }, [loadCartoesEmUso]);

  // Auto-refresh a cada 25 segundos (fallback de polling; realtime cobre atualizações imediatas)
  useEffect(() => {
    if (menuAtivo === 'cartao') {
      const interval = setInterval(() => {
        loadCartoesEmUso();
        loadComandas();
      }, 25000);
      return () => clearInterval(interval);
    }
  }, [menuAtivo, loadCartoesEmUso]);

  // Funções auxiliares para formatação
  const formatarTempo = (minutos: number): string => {
    if (minutos < 60) return `${minutos}min`;
    const horas = Math.floor(minutos / 60);
    const mins = minutos % 60;
    return mins > 0 ? `${horas}h ${mins}min` : `${horas}h`;
  };

  const getCorTempo = (minutos: number): string => {
    if (minutos < 30) return 'text-green-600 bg-green-100';
    if (minutos < 60) return 'text-yellow-600 bg-yellow-100';
    if (minutos < 120) return 'text-orange-600 bg-orange-100';
    return 'text-red-600 bg-red-100';
  };

  // Calcula o tempo em uso em minutos a partir do horaBloqueio (cálculo em tempo real no cliente)
  const calcularTempoAtual = (horaBloqueio?: string): number => {
    if (!horaBloqueio) return 0;
    const inicio = new Date(horaBloqueio).getTime();
    if (isNaN(inicio)) return 0;
    return Math.floor((Date.now() - inicio) / 60000);
  };

  const compararComandas = (a: CartaoEmUso, b: CartaoEmUso) => {
    if (ordenacao === 'numero-asc') return a.numeroCartao - b.numeroCartao;
    if (ordenacao === 'numero-desc') return b.numeroCartao - a.numeroCartao;

    const aBloqueada = a.status === 'BLOQUEADA';
    const bBloqueada = b.status === 'BLOQUEADA';
    if (aBloqueada !== bBloqueada) return aBloqueada ? -1 : 1;

    const tempoA = aBloqueada ? calcularTempoAtual(a.horaBloqueio) : 0;
    const tempoB = bBloqueada ? calcularTempoAtual(b.horaBloqueio) : 0;
    return ordenacao === 'tempo-asc' ? tempoA - tempoB : tempoB - tempoA;
  };

  // Filtrar comandas por status e ordenar sem alterar a lista original.
  const comandasFiltradas = cartoesEmUso
    .filter(cartao => {
      if (filtroStatus === 'TODAS') return true;
      return cartao.status === filtroStatus;
    })
    .sort(compararComandas);

  // Sistema de alertas - desativado temporariamente
  // const comandasBloqueadas = comandas.filter(c => c.statusAtual === 'BLOQUEADA');
  // const alertas = useAlertasComandas(comandasBloqueadas);

  // Handler de liberação direta de comanda (sem tela de valor)
  const handleLiberarCartao = async () => {
    if (!numeroCartao || !user?.id) return;

    const numero = parseInt(numeroCartao);
    if (isNaN(numero) || numero <= 0) {
      setErrorMessage('Digite um número de comanda válido');
      setTimeout(() => setErrorMessage(null), 3000);
      return;
    }

    try {
      setLoading(true);
      setErrorMessage(null);

      // Consultar se a comanda está bloqueada
      const resultado = await comandaService.consultarPorCartao(numero);

      if (!resultado) {
        setErrorMessage(`Comanda #${String(numero).padStart(3, '0')} não encontrada no sistema`);
        setTimeout(() => setErrorMessage(null), 5000);
        return;
      }

      if (resultado.jaLiberada) {
        setErrorMessage(`Comanda #${String(numero).padStart(3, '0')} já está liberada`);
        setTimeout(() => setErrorMessage(null), 5000);
        return;
      }

      // Liberar via fecharComanda para disparar notificação realtime
      await comandaService.fecharComanda({
        tipoOrigem: 'cartao',
        numeroCartao: numero,
        usuarioId: user.id,
        valorConsumo: 0,
      });

      // Gerar XML de saída — aguarda conclusão real; reverte banco se falhar
      const xmlResult = await comandaService.saveComandaXml(numero, 'L', {
        rollbackNumeroCartao: numero,
        rollbackUsuarioId: user.id,
        rollbackOperacao: 'liberacao',
      });

      if (!xmlResult.success) {
        const msg = xmlResult.rolledBack
          ? `Falha ao gerar XML — liberação cancelada e revertida. Verifique a pasta de rede.`
          : `Falha ao gerar XML. Comanda liberada no banco mas XML não gravado. Contate o administrador.`;
        setErrorMessage(msg);
        loadCartoesEmUso();
        setTimeout(() => setErrorMessage(null), 8000);
        return;
      }

      setSuccessMessage(`Comanda #${String(numero).padStart(3, '0')} liberada com sucesso!`);
      setNumeroCartao('');
      loadComandas();
      loadCartoesEmUso();
      setTimeout(() => setSuccessMessage(null), 3000);
      inputRef.current?.focus();

    } catch (error: unknown) {
      const errorMsg = error instanceof Error ? error.message : 'Erro ao liberar comanda';
      setErrorMessage(errorMsg);
      setTimeout(() => setErrorMessage(null), 5000);
    } finally {
      setLoading(false);
    }
  };

  // Handler de tecla Enter
  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && numeroCartao) {
      handleLiberarCartao();
    }
  };

  // Atalhos de teclado
  useEffect(() => {
    const handleGlobalKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        e.preventDefault();
        setNumeroCartao('');
        inputRef.current?.focus();
      } else if (e.key === 'F2') {
        e.preventDefault();
        setFiltroStatus(f => f === 'TODAS' ? 'BLOQUEADA' : f === 'BLOQUEADA' ? 'LIBERADA' : 'TODAS');
      } else if (e.key === 'F3') {
        e.preventDefault();
        inputRef.current?.focus();
      }
    };

    window.addEventListener('keydown', handleGlobalKey);
    return () => window.removeEventListener('keydown', handleGlobalKey);
  }, []);

  // Handler de clique em cartao da lista - libera diretamente com confirmacao
  const handleCartaoClick = (cartao: CartaoEmUso) => {
    if (!user?.id || cartao.status !== 'BLOQUEADA') return;
    setCartaoParaLiberar(cartao);
  };

  const confirmarLiberacaoCartaoDaLista = async () => {
    if (!user?.id || !cartaoParaLiberar) return;

    const cartao = cartaoParaLiberar;

    try {
      setLoading(true);

      // Liberar via fecharComanda para disparar notificação realtime
      await comandaService.fecharComanda({
        tipoOrigem: 'cartao',
        numeroCartao: cartao.numeroCartao,
        usuarioId: user.id,
        valorConsumo: 0,
      });

      const xmlResult = await comandaService.saveComandaXml(cartao.numeroCartao, 'L', {
        rollbackNumeroCartao: cartao.numeroCartao,
        rollbackUsuarioId: user.id,
        rollbackOperacao: 'liberacao',
      });

      if (!xmlResult.success) {
        const msg = xmlResult.rolledBack
          ? `Falha ao gerar XML — liberação cancelada e revertida. Verifique a pasta de rede.`
          : `Falha ao gerar XML. Comanda liberada no banco mas XML não gravado. Contate o administrador.`;
        setErrorMessage(msg);
        setCartaoParaLiberar(null);
        loadCartoesEmUso();
        setTimeout(() => setErrorMessage(null), 8000);
        return;
      }

      setSuccessMessage(`Comanda #${String(cartao.numeroCartao).padStart(3, '0')} liberada com sucesso!`);
      setCartaoParaLiberar(null);
      loadComandas();
      loadCartoesEmUso();
      setTimeout(() => setSuccessMessage(null), 3000);
      inputRef.current?.focus();

    } catch (error: unknown) {
      const errorMsg = error instanceof Error ? error.message : 'Erro ao liberar comanda';
      setErrorMessage(errorMsg);
      setTimeout(() => setErrorMessage(null), 5000);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="h-full flex flex-col bg-gray-50">
      <div className="flex flex-1 overflow-hidden min-h-0">
      {/* Menu Lateral Esquerdo */}
      <div className="terminal-sidebar w-64 xl:w-72 bg-white border-r border-gray-200 flex flex-col min-h-0">
        {/* Header do Menu */}
        <div className="terminal-sidebar-section p-3 xl:p-4 border-b border-gray-100">
          <h2 className="terminal-sidebar-title text-base xl:text-lg font-bold text-gray-800">Terminal de Saída</h2>
          <p className="text-sm text-gray-500">Liberação de Comandas</p>
        </div>

        {/* Estatísticas / Resumo */}
        <div className="terminal-sidebar-section p-3 xl:p-4 border-b border-gray-100">
          <p className="text-xs font-semibold text-gray-500 uppercase mb-3">Resumo</p>
          <div className="grid grid-cols-2 gap-3">
            <div className="bg-orange-50 rounded-xl p-3 text-center">
              <p className="text-2xl font-bold text-orange-600">{totalBloqueadas}</p>
              <p className="text-xs text-orange-700">Bloqueadas</p>
            </div>
            <div className="bg-green-50 rounded-xl p-3 text-center">
              <p className="text-2xl font-bold text-green-600">{totalLiberadas}</p>
              <p className="text-xs text-green-700">Liberadas</p>
            </div>
          </div>
        </div>

        {/* Filtro de Status */}
        <div className="terminal-sidebar-scroll visible-scrollbar p-3 xl:p-4 flex-1 min-h-0 pb-10">
          <p className="text-xs font-semibold text-gray-500 uppercase mb-3">Filtrar Lista</p>
          <div className="flex flex-col gap-2">
            {(['TODAS', 'BLOQUEADA', 'LIBERADA'] as FiltroStatus[]).map((status) => (
              <button
                key={status}
                onClick={() => setFiltroStatus(status)}
                className={`
                  px-3 py-2 rounded-lg text-sm font-medium transition-all
                  ${filtroStatus === status 
                    ? 'bg-green-100 text-green-700 border border-green-200' 
                    : 'bg-gray-50 text-gray-600 hover:bg-gray-100 border border-transparent'
                  }
                `}
              >
                <div className="flex items-center gap-2">
                  <Filter className="w-4 h-4" />
                  {status === 'TODAS' ? 'Todas' : status === 'BLOQUEADA' ? 'Bloqueadas' : 'Liberadas'}
                </div>
              </button>
            ))}
          </div>

          <p className="text-xs font-semibold text-gray-500 uppercase mt-5 mb-3">Ordenar por</p>
          <select
            value={ordenacao}
            onChange={(e) => setOrdenacao(e.target.value as OrdenacaoComandas)}
            className="compact-select w-full px-3 py-2 rounded-lg text-sm bg-gray-50 text-gray-700 border border-gray-200 focus:outline-none focus:ring-2 focus:ring-primary-200"
          >
            <option value="numero-asc">Numero: menor para maior</option>
            <option value="numero-desc">Numero: maior para menor</option>
            <option value="tempo-desc">Tempo de uso: maior primeiro</option>
            <option value="tempo-asc">Tempo de uso: menor primeiro</option>
          </select>
        </div>
      </div>

      {/* Conteúdo Principal */}
      <div className="flex-1 flex flex-col overflow-hidden min-w-0">
        {/* Mensagens de Sucesso/Erro */}
        {(successMessage || errorMessage) && (
          <div className={`m-4 p-4 rounded-xl flex items-center gap-3 animate-fade-in ${
            errorMessage 
              ? 'bg-red-50 border border-red-200' 
              : 'bg-green-50 border border-green-200'
          }`}>
            {errorMessage ? (
              <AlertCircle className="w-5 h-5 text-red-600" />
            ) : (
              <CheckCircle className="w-5 h-5 text-green-600" />
            )}
            <p className={`text-sm font-medium ${
              errorMessage ? 'text-red-800' : 'text-green-800'
            }`}>{errorMessage || successMessage}</p>
          </div>
        )}

        {/* Área de Conteúdo Scrollável */}
        <div className="terminal-main-content flex-1 overflow-y-auto p-4 xl:p-6">
          {/* CONTEÚDO: CARTÃO */}
          {menuAtivo === 'cartao' && (
            <div className="space-y-6 animate-fade-in">
              {/* Card de Input */}
              <div className="terminal-card bg-white rounded-2xl shadow-sm border border-gray-100 p-4 xl:p-6">
                <div className="flex items-center gap-3 mb-4 xl:mb-6">
                  <div className="terminal-card-icon w-10 h-10 xl:w-12 xl:h-12 bg-green-500 rounded-xl flex items-center justify-center">
                    <Unlock className="w-5 h-5 xl:w-6 xl:h-6 text-white" />
                  </div>
                  <div>
                    <h3 className="terminal-card-title text-lg xl:text-xl font-bold text-gray-800">Liberar Comanda</h3>
                    <p className="text-gray-500 text-sm">Digite o número da comanda para liberar (saída)</p>
                  </div>
                </div>

                {/* Input de Cartão */}
                <div className="flex flex-col xl:flex-row gap-3 xl:gap-4">
                  <div className="flex-1 relative">
                    <span className="absolute left-4 top-1/2 -translate-y-1/2 text-gray-400 text-2xl font-bold">#</span>
                    <input
                      ref={inputRef}
                      type="text"
                      value={numeroCartao}
                      onChange={(e) => setNumeroCartao(e.target.value.replace(/\D/g, '').slice(0, 3))}
                      onKeyDown={handleKeyDown}
                      placeholder="000"
                      className="w-full pl-12 pr-4 py-3 xl:py-4 text-2xl xl:text-3xl font-bold text-center border-2 border-gray-200 rounded-xl 
                                 focus:outline-none focus:border-green-500 focus:ring-4 focus:ring-green-100 transition-all"
                      maxLength={3}
                    />
                  </div>
                  <button
                    onClick={handleLiberarCartao}
                    disabled={!numeroCartao || loading}
                    className={`
                      terminal-action-button px-6 xl:px-8 py-3 xl:py-4 rounded-xl font-bold text-white flex items-center justify-center gap-3 transition-all xl:min-w-[190px]
                      ${!numeroCartao || loading 
                        ? 'bg-gray-300 cursor-not-allowed' 
                        : 'bg-green-500 hover:bg-green-600 shadow-lg hover:shadow-xl active:scale-95'
                      }
                    `}
                  >
                    {loading ? (
                      <RefreshCw className="w-5 h-5 animate-spin" />
                    ) : (
                      <Unlock className="w-5 h-5" />
                    )}
                    <span>LIBERAR</span>
                  </button>
                </div>

                <p className="text-center text-sm text-gray-400 mt-4">
                  Pressione <kbd className="px-2 py-1 bg-gray-100 rounded text-xs font-mono">ENTER</kbd> para confirmar
                </p>
              </div>

              {/* Lista de Comandas */}
              <div className="bg-white rounded-2xl shadow-sm border border-gray-100 overflow-hidden">
                {/* Header da Lista */}
                <div className="px-6 py-4 border-b border-gray-100 flex items-center justify-between">
                  <div className="flex items-center gap-3">
                    <CreditCard className="w-5 h-5 text-gray-500" />
                    <h3 className="font-semibold text-gray-800">Comandas</h3>
                    <span className="px-2 py-0.5 text-xs font-bold bg-gray-100 text-gray-600 rounded-full">
                      {comandasFiltradas.length}
                    </span>
                  </div>
                  <button
                    onClick={loadCartoesEmUso}
                    disabled={loadingCartoes}
                    className="text-gray-500 hover:text-gray-700 p-2 hover:bg-gray-100 rounded-lg transition-all"
                  >
                    <RefreshCw className={`w-5 h-5 ${loadingCartoes ? 'animate-spin' : ''}`} />
                  </button>
                </div>

                {/* Lista */}
                {loadingCartoes ? (
                  <div className="p-8 text-center">
                    <RefreshCw className="w-8 h-8 text-gray-300 mx-auto mb-3 animate-spin" />
                    <p className="text-gray-500">Carregando comandas...</p>
                  </div>
                ) : comandasFiltradas.length === 0 ? (
                  <div className="p-8 text-center">
                    <CreditCard className="w-12 h-12 text-gray-300 mx-auto mb-3" />
                    <p className="text-gray-500">
                      {filtroStatus === 'TODAS' 
                        ? 'Nenhuma comanda registrada' 
                        : `Nenhuma comanda ${filtroStatus === 'BLOQUEADA' ? 'bloqueada' : 'liberada'}`
                      }
                    </p>
                  </div>
                ) : (
                  <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5 gap-4 p-4">
                    {comandasFiltradas.map((cartao) => (
                      <div
                        key={cartao.comandaId}
                        className={`
                          p-4 rounded-xl border-2 transition-all hover:shadow-md
                          ${cartao.status === 'BLOQUEADA' 
                            ? 'bg-orange-50 border-orange-200' 
                            : 'bg-green-50 border-green-200'
                          }
                        `}
                      >
                        {/* Número do Cartão */}
                        <div className="flex items-center justify-between mb-3">
                          <span className={`
                            text-2xl font-bold
                            ${cartao.status === 'BLOQUEADA' ? 'text-orange-700' : 'text-green-700'}
                          `}>
                            #{String(cartao.numeroCartao).padStart(3, '0')}
                          </span>
                          <span className={`
                            px-2 py-1 rounded-full text-xs font-bold
                            ${cartao.status === 'BLOQUEADA' 
                              ? 'bg-orange-200 text-orange-800' 
                              : 'bg-green-200 text-green-800'
                            }
                          `}>
                            {cartao.status === 'BLOQUEADA' ? (
                              <Lock className="w-3 h-3 inline mr-1" />
                            ) : (
                              <Unlock className="w-3 h-3 inline mr-1" />
                            )}
                            {cartao.status === 'BLOQUEADA' ? 'Em uso' : 'Livre'}
                          </span>
                        </div>

                        {/* Info adicional quando bloqueada */}
                        {cartao.status === 'BLOQUEADA' && (
                          <div className="flex items-center gap-2">
                            <Clock className="w-4 h-4 text-gray-400" />
                            <span className={`text-xs font-medium px-2 py-0.5 rounded-full ${getCorTempo(calcularTempoAtual(cartao.horaBloqueio))}`}>
                              {formatarTempo(calcularTempoAtual(cartao.horaBloqueio))}
                            </span>
                          </div>
                        )}

                        {cartao.status === 'BLOQUEADA' && (
                          <button
                            onClick={() => handleCartaoClick(cartao)}
                            disabled={loading}
                            className="mt-3 w-full inline-flex items-center justify-center gap-2 rounded-lg border border-green-200 bg-white/70 px-3 py-2 text-xs font-semibold text-green-700 hover:bg-green-100 disabled:opacity-50"
                          >
                            <Unlock className="w-3.5 h-3.5" />
                            Liberar
                          </button>
                        )}
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>
          )}
        </div>
      </div>
      </div> {/* fim flex flex-1 overflow-hidden */}
      <TerminalFooterAtalhos items={[
        { key: 'ESC', label: 'Limpar campo' },
        { key: 'F2', label: filtroStatus === 'TODAS' ? 'Filtro: Todas' : filtroStatus === 'BLOQUEADA' ? 'Filtro: Bloqueadas' : 'Filtro: Liberadas' },
        { key: 'F3', label: 'Foco no campo' },
        { key: 'ENTER', label: 'Confirmar' },
      ]} />
      <ConfirmDialog
        isOpen={!!cartaoParaLiberar}
        onClose={() => setCartaoParaLiberar(null)}
        onConfirm={confirmarLiberacaoCartaoDaLista}
        title="Liberar comanda"
        message={`Deseja liberar a comanda #${String(cartaoParaLiberar?.numeroCartao ?? 0).padStart(3, '0')}? Ela ficará disponível novamente para uso.`}
        confirmLabel="Liberar"
        cancelLabel="Cancelar"
        variant="info"
        loading={loading}
      />
    </div>
  );
}
