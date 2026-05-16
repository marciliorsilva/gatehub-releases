import { useState, useEffect, useRef } from 'react';
import { logger } from '../../../shared/services/loggerService';
import { DatabaseErrorBanner } from '../../../shared/components/DatabaseErrorBanner';
import { 
  CheckCircle, 
  Clock, 
  CreditCard, 
  RefreshCw,
  Lock,
  Unlock,
  AlertCircle,
  Filter,
  ArrowRightLeft
} from 'lucide-react';
import { comandaService, type Comanda, type CartaoEmUso } from '../services/comandaService';
import { useAuth } from '../../../app/contexts/AuthContext';
import { TerminalFooterAtalhos } from '../../terminais/components/TerminalComponents';
import { ConfirmDialog } from '../../admin/components/AdminComponents';

// Tipo de operação
type TipoOperacao = 'bloquear' | 'liberar';

// Tipo de filtro de status
type FiltroStatus = 'TODAS' | 'BLOQUEADA' | 'LIBERADA';
type OrdenacaoComandas = 'numero-asc' | 'numero-desc' | 'tempo-asc' | 'tempo-desc';

/**
 * Terminal do Operador Geral
 * Permite tanto bloquear quanto liberar comandas
 */
export function TerminalOperadorGeral() {
  const { user } = useAuth();
  const [comandas, setComandas] = useState<Comanda[]>([]);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  // Estado de erro de banco
  const [dbError, setDbError] = useState<Error | null>(null);
  const [retrying, setRetrying] = useState(false);

  // Tipo de operação selecionada
  const [operacao, setOperacao] = useState<TipoOperacao>('bloquear');

  // Estado para cartões
  const [cartoesEmUso, setCartoesEmUso] = useState<CartaoEmUso[]>([]);
  const [loadingCartoes, setLoadingCartoes] = useState(false);
  const [totalBloqueadas, setTotalBloqueadas] = useState(0);
  const [totalLiberadas, setTotalLiberadas] = useState(0);
  const [cartaoParaAlternar, setCartaoParaAlternar] = useState<CartaoEmUso | null>(null);

  // Filtro de status na listagem
  const [filtroStatus, setFiltroStatus] = useState<FiltroStatus>('TODAS');
  const [ordenacao, setOrdenacao] = useState<OrdenacaoComandas>('numero-asc');

  // Estado do input de cartão
  const [numeroCartao, setNumeroCartao] = useState('');
  const inputRef = useRef<HTMLInputElement>(null);
  // Guard anti-concorrência — impede que o polling dispare chamadas sobrepostas
  const loadingComandasRef = useRef(false);
  // Tick para forçar re-render e atualizar tempo dos cartões em uso
  const [, setTick] = useState(0);

  const isDbErr = (err: unknown) =>
    (err as Error & { errorCode?: string })?.errorCode === 'DB_NOT_CONFIGURED';

  const handleRetry = async () => {
    setRetrying(true);
    setDbError(null); // resetar faz os useEffects abaixo reiniciarem
    setRetrying(false);
  };

  // Focar no input
  useEffect(() => {
    if (inputRef.current) {
      inputRef.current.focus();
    }
  }, [operacao]);

  // Carregar ao montar e a cada 30s; pausa quando banco inacessível
  useEffect(() => {
    if (dbError) return;
    loadComandas();
    loadCartoesEmUso();
    const interval = setInterval(loadCartoesEmUso, 5000);
    const tick = setInterval(() => setTick(t => t + 1), 60000);
    return () => { clearInterval(interval); clearInterval(tick); };
  }, [dbError]); // eslint-disable-line react-hooks/exhaustive-deps

  const loadComandas = async () => {
    try {
      const data = await comandaService.listComandas();
      setComandas(data);
    } catch (error) {
      if (isDbErr(error)) { setDbError(error as Error); return; }
      logger.error('Erro ao carregar comandas', 'TerminalOperadorGeral', error instanceof Error ? error : undefined);
    }
  };

  const loadCartoesEmUso = async () => {
    if (loadingComandasRef.current) return; // evita chamadas sobrepostas do polling
    loadingComandasRef.current = true;
    try {
      setLoadingCartoes(true);
      const data = await comandaService.listarTodasComandas();
      setCartoesEmUso(data.comandas);
      setTotalBloqueadas(data.bloqueadas);
      setTotalLiberadas(data.liberadas);
    } catch (error) {
      if (isDbErr(error)) { setDbError(error as Error); return; }
      logger.error('Erro ao carregar todas as comandas', 'TerminalOperadorGeral', error instanceof Error ? error : undefined);
    } finally {
      setLoadingCartoes(false);
      loadingComandasRef.current = false;
    }
  };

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

  // Handler de bloqueio de comanda
  const handleBloquearCartao = async () => {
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

      const resultado = await comandaService.consultarPorCartao(numero);

      if (!resultado) {
        setErrorMessage(`Comanda #${String(numero).padStart(3, '0')} não encontrada no sistema`);
        setTimeout(() => setErrorMessage(null), 5000);
        return;
      }

      if (!resultado.jaLiberada) {
        setErrorMessage(`Comanda #${String(numero).padStart(3, '0')} já está em uso`);
        setTimeout(() => setErrorMessage(null), 5000);
        return;
      }

      await comandaService.abrirPorCartao(numero, user.id);

      const xmlResult = await comandaService.saveComandaXml(numero, 'C', {
        rollbackNumeroCartao: numero,
        rollbackUsuarioId: user.id,
        rollbackOperacao: 'bloqueio',
      });

      if (!xmlResult.success) {
        const msg = xmlResult.rolledBack
          ? `Falha ao gerar XML — bloqueio cancelado e revertido. Verifique a pasta de rede.`
          : `Falha ao gerar XML. Comanda bloqueada no banco mas XML não gravado. Contate o administrador.`;
        setErrorMessage(msg);
        loadCartoesEmUso();
        setTimeout(() => setErrorMessage(null), 8000);
        return;
      }

      setSuccessMessage(`Comanda #${String(numero).padStart(3, '0')} bloqueada com sucesso!`);
      setNumeroCartao('');
      loadCartoesEmUso();
      loadComandas();
      setTimeout(() => setSuccessMessage(null), 3000);
      inputRef.current?.focus();

    } catch (error: unknown) {
      const errorMsg = error instanceof Error ? error.message : 'Erro ao bloquear comanda';
      setErrorMessage(errorMsg);
      setTimeout(() => setErrorMessage(null), 5000);
    } finally {
      setLoading(false);
    }
  };

  // Handler de liberação de comanda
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

      const xmlResultLib = await comandaService.saveComandaXml(numero, 'L', {
        rollbackNumeroCartao: numero,
        rollbackUsuarioId: user.id,
        rollbackOperacao: 'liberacao',
      });

      if (!xmlResultLib.success) {
        const msg = xmlResultLib.rolledBack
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

  const handleAlternarCartaoDaLista = (cartao: CartaoEmUso) => {
    if (!user?.id) return;
    setCartaoParaAlternar(cartao);
  };

  const confirmarAlternarCartaoDaLista = async () => {
    if (!user?.id || !cartaoParaAlternar) return;

    const cartao = cartaoParaAlternar;
    const numeroFormatado = String(cartao.numeroCartao).padStart(3, '0');
    const liberar = cartao.status === 'BLOQUEADA';

    try {
      setLoading(true);
      setErrorMessage(null);

      let xmlResult: { success: boolean; rolledBack: boolean };

      if (liberar) {
        await comandaService.fecharComanda({
          tipoOrigem: 'cartao',
          numeroCartao: cartao.numeroCartao,
          usuarioId: user.id,
          valorConsumo: 0,
        });
        xmlResult = await comandaService.saveComandaXml(cartao.numeroCartao, 'L', {
          rollbackNumeroCartao: cartao.numeroCartao,
          rollbackUsuarioId: user.id,
          rollbackOperacao: 'liberacao',
        });
      } else {
        await comandaService.abrirPorCartao(cartao.numeroCartao, user.id);
        xmlResult = await comandaService.saveComandaXml(cartao.numeroCartao, 'C', {
          rollbackNumeroCartao: cartao.numeroCartao,
          rollbackUsuarioId: user.id,
          rollbackOperacao: 'bloqueio',
        });
      }

      if (!xmlResult.success) {
        const acao = liberar ? 'liberação' : 'bloqueio';
        const msg = xmlResult.rolledBack
          ? `Falha ao gerar XML — ${acao} cancelado e revertido. Verifique a pasta de rede.`
          : `Falha ao gerar XML. Comanda atualizada no banco mas XML não gravado. Contate o administrador.`;
        setErrorMessage(msg);
        setCartaoParaAlternar(null);
        loadCartoesEmUso();
        setTimeout(() => setErrorMessage(null), 8000);
        return;
      }

      setSuccessMessage(`Comanda #${numeroFormatado} ${liberar ? 'liberada' : 'bloqueada'} com sucesso!`);
      setCartaoParaAlternar(null);
      loadComandas();
      loadCartoesEmUso();
      setTimeout(() => setSuccessMessage(null), 3000);
      inputRef.current?.focus();
    } catch (error: unknown) {
      const errorMsg = error instanceof Error ? error.message : 'Erro ao alterar comanda';
      setErrorMessage(errorMsg);
      setTimeout(() => setErrorMessage(null), 5000);
    } finally {
      setLoading(false);
    }
  };

  // Handler principal baseado na operação selecionada
  const handleSubmit = () => {
    if (operacao === 'bloquear') {
      handleBloquearCartao();
    } else {
      handleLiberarCartao();
    }
  };

  // Handler de tecla Enter
  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && numeroCartao) {
      handleSubmit();
    }
  };

  // Atalhos de teclado
  useEffect(() => {
    const handleGlobalKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        e.preventDefault();
        setNumeroCartao('');
        inputRef.current?.focus();
      } else if (e.key === 'Tab') {
        e.preventDefault();
        setOperacao(op => op === 'bloquear' ? 'liberar' : 'bloquear');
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

  // Cores baseadas na operação
  const getCoresOperacao = () => {
    if (operacao === 'bloquear') {
      return {
        primary: 'orange',
        bg: 'bg-orange-500',
        bgLight: 'bg-orange-50',
        bgLighter: 'bg-orange-100',
        border: 'border-orange-200',
        borderFocus: 'focus:border-orange-500 focus:ring-orange-100',
        text: 'text-orange-700',
        textDark: 'text-orange-800',
        hover: 'hover:bg-orange-600',
        ring: 'focus:ring-4'
      };
    }
    return {
      primary: 'green',
      bg: 'bg-green-500',
      bgLight: 'bg-green-50',
      bgLighter: 'bg-green-100',
      border: 'border-green-200',
      borderFocus: 'focus:border-green-500 focus:ring-green-100',
      text: 'text-green-700',
      textDark: 'text-green-800',
      hover: 'hover:bg-green-600',
      ring: 'focus:ring-4'
    };
  };

  const cores = getCoresOperacao();

  return (
    <div className="h-full flex flex-col bg-gray-50">
      {/* Banner de erro de banco */}
      {dbError && (
        <DatabaseErrorBanner
          message={dbError.message}
          onRetry={handleRetry}
          retrying={retrying}
        />
      )}

      {/* Layout principal (oculto quando banco não disponível) */}
      {!dbError && <><div className="flex flex-1 overflow-hidden min-h-0">
      {/* Menu Lateral Esquerdo */}
      <div className="terminal-sidebar w-64 xl:w-72 bg-white border-r border-gray-200 flex flex-col min-h-0">
        {/* Header do Menu */}
        <div className="terminal-sidebar-section p-3 xl:p-4 border-b border-gray-100">
          <h2 className="terminal-sidebar-title text-base xl:text-lg font-bold text-gray-800">Terminal Geral</h2>
          <p className="text-sm text-gray-500">Bloqueio e Liberação</p>
        </div>

        {/* Seletor de Operação */}
        <div className="terminal-sidebar-section p-3 xl:p-4 border-b border-gray-100">
          <p className="text-xs font-semibold text-gray-500 uppercase mb-3">Operação</p>
          <div className="space-y-2">
            {/* Botão Bloquear */}
            <button
              onClick={() => setOperacao('bloquear')}
              className={`
                w-full flex items-center justify-between px-4 py-3 rounded-xl transition-all duration-200
                ${operacao === 'bloquear' 
                  ? 'bg-orange-50 text-orange-700 border-2 border-orange-200 shadow-sm' 
                  : 'text-gray-600 hover:bg-gray-50 border-2 border-transparent'
                }
              `}
            >
              <div className="flex items-center gap-3">
                <div className={`
                  w-10 h-10 rounded-lg flex items-center justify-center
                  ${operacao === 'bloquear' ? 'bg-orange-500' : 'bg-gray-100'}
                `}>
                  <Lock className={`w-5 h-5 ${operacao === 'bloquear' ? 'text-white' : 'text-gray-500'}`} />
                </div>
                <div className="text-left">
                  <span className="font-medium block">Bloquear</span>
                  <span className="text-xs text-gray-500">Entrada</span>
                </div>
              </div>
            </button>

            {/* Botão Liberar */}
            <button
              onClick={() => setOperacao('liberar')}
              className={`
                w-full flex items-center justify-between px-4 py-3 rounded-xl transition-all duration-200
                ${operacao === 'liberar' 
                  ? 'bg-green-50 text-green-700 border-2 border-green-200 shadow-sm' 
                  : 'text-gray-600 hover:bg-gray-50 border-2 border-transparent'
                }
              `}
            >
              <div className="flex items-center gap-3">
                <div className={`
                  w-10 h-10 rounded-lg flex items-center justify-center
                  ${operacao === 'liberar' ? 'bg-green-500' : 'bg-gray-100'}
                `}>
                  <Unlock className={`w-5 h-5 ${operacao === 'liberar' ? 'text-white' : 'text-gray-500'}`} />
                </div>
                <div className="text-left">
                  <span className="font-medium block">Liberar</span>
                  <span className="text-xs text-gray-500">Saída</span>
                </div>
              </div>
            </button>
          </div>
        </div>

        {/* Estatísticas */}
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
          {/* Atalhos removidos do rodapé */}
          <div className="flex flex-col gap-2">
            {(['TODAS', 'BLOQUEADA', 'LIBERADA'] as FiltroStatus[]).map((status) => (
              <button
                key={status}
                onClick={() => setFiltroStatus(status)}
                className={`
                  px-3 py-2 rounded-lg text-sm font-medium transition-all
                  ${filtroStatus === status 
                    ? 'bg-blue-100 text-blue-700 border border-blue-200' 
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
          <div className="space-y-6 animate-fade-in">
            {/* Card de Input */}
            <div className="terminal-card bg-white rounded-2xl shadow-sm border border-gray-100 p-4 xl:p-6">
              <div className="flex items-center gap-3 mb-4 xl:mb-6">
                <div className={`terminal-card-icon w-10 h-10 xl:w-12 xl:h-12 ${cores.bg} rounded-xl flex items-center justify-center`}>
                  {operacao === 'bloquear' ? (
                    <Lock className="w-5 h-5 xl:w-6 xl:h-6 text-white" />
                  ) : (
                    <Unlock className="w-5 h-5 xl:w-6 xl:h-6 text-white" />
                  )}
                </div>
                <div>
                  <h3 className="terminal-card-title text-lg xl:text-xl font-bold text-gray-800">
                    {operacao === 'bloquear' ? 'Bloquear Comanda' : 'Liberar Comanda'}
                  </h3>
                  <p className="text-gray-500 text-sm">
                    {operacao === 'bloquear' 
                      ? 'Digite o número da comanda para bloquear (entrada)' 
                      : 'Digite o número da comanda para liberar (saída)'
                    }
                  </p>
                </div>

                {/* Indicador de modo */}
                <div className="ml-auto">
                  <span className={`
                    inline-flex items-center gap-2 px-4 py-2 rounded-full text-sm font-semibold
                    ${operacao === 'bloquear' 
                      ? 'bg-orange-100 text-orange-700' 
                      : 'bg-green-100 text-green-700'
                    }
                  `}>
                    <ArrowRightLeft className="w-4 h-4" />
                    {operacao === 'bloquear' ? 'ENTRADA' : 'SAÍDA'}
                  </span>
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
                    className={`w-full pl-12 pr-4 py-3 xl:py-4 text-2xl xl:text-3xl font-bold text-center border-2 border-gray-200 rounded-xl 
                               focus:outline-none ${cores.borderFocus} ${cores.ring} transition-all`}
                    maxLength={3}
                  />
                </div>
                <button
                  onClick={handleSubmit}
                  disabled={!numeroCartao || loading}
                  className={`
                    terminal-action-button px-6 xl:px-8 py-3 xl:py-4 rounded-xl font-bold text-white flex items-center justify-center gap-3 transition-all xl:min-w-[190px]
                    ${cores.bg} ${cores.hover}
                    disabled:opacity-50 disabled:cursor-not-allowed
                  `}
                >
                  {loading ? (
                    <RefreshCw className="w-6 h-6 animate-spin" />
                  ) : operacao === 'bloquear' ? (
                    <Lock className="w-6 h-6" />
                  ) : (
                    <Unlock className="w-6 h-6" />
                  )}
                  <span className="text-lg">
                    {operacao === 'bloquear' ? 'Bloquear' : 'Liberar'}
                  </span>
                </button>
              </div>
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
                        <div className="space-y-2">
                          {/* Tempo */}
                          <div className="flex items-center gap-2">
                            <Clock className="w-4 h-4 text-gray-400" />
                            <span className={`text-xs font-medium px-2 py-0.5 rounded-full ${getCorTempo(calcularTempoAtual(cartao.horaBloqueio))}`}>
                              {formatarTempo(calcularTempoAtual(cartao.horaBloqueio))}
                            </span>
                          </div>
                          {/* Valor de consumo - implementar em versão futura */}
                        </div>
                      )}

                      <button
                        onClick={() => handleAlternarCartaoDaLista(cartao)}
                        disabled={loading}
                        className={`mt-3 w-full inline-flex items-center justify-center gap-2 rounded-lg border px-3 py-2 text-xs font-semibold disabled:opacity-50 ${
                          cartao.status === 'BLOQUEADA'
                            ? 'border-green-200 bg-white/70 text-green-700 hover:bg-green-100'
                            : 'border-orange-200 bg-white/70 text-orange-700 hover:bg-orange-100'
                        }`}
                      >
                        {cartao.status === 'BLOQUEADA' ? <Unlock className="w-3.5 h-3.5" /> : <Lock className="w-3.5 h-3.5" />}
                        {cartao.status === 'BLOQUEADA' ? 'Liberar' : 'Bloquear'}
                      </button>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>
        </div>
      </div>
      </div>
      <TerminalFooterAtalhos items={[
        { key: 'ESC', label: 'Limpar campo' },
        { key: 'Tab', label: operacao === 'bloquear' ? 'Modo: Bloquear' : 'Modo: Liberar' },
        { key: 'F2', label: filtroStatus === 'TODAS' ? 'Filtro: Todas' : filtroStatus === 'BLOQUEADA' ? 'Filtro: Bloqueadas' : 'Filtro: Liberadas' },
        { key: 'F3', label: 'Foco no campo' },
        { key: 'ENTER', label: 'Confirmar' },
      ]} />
      </>}

      <ConfirmDialog
        isOpen={!!cartaoParaAlternar}
        onClose={() => setCartaoParaAlternar(null)}
        onConfirm={confirmarAlternarCartaoDaLista}
        title={cartaoParaAlternar?.status === 'BLOQUEADA' ? 'Liberar comanda' : 'Bloquear comanda'}
        message={`Deseja ${cartaoParaAlternar?.status === 'BLOQUEADA' ? 'liberar' : 'bloquear'} a comanda #${String(cartaoParaAlternar?.numeroCartao ?? 0).padStart(3, '0')}?`}
        confirmLabel={cartaoParaAlternar?.status === 'BLOQUEADA' ? 'Liberar' : 'Bloquear'}
        cancelLabel="Cancelar"
        variant={cartaoParaAlternar?.status === 'BLOQUEADA' ? 'info' : 'warning'}
        loading={loading}
      />

    </div>
  );
}
