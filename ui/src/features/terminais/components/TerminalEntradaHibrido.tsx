/* eslint-disable */
// @ts-nocheck
/**
 * Terminal de Entrada - Consumo/Lancamento de Produtos
 * Layout semelhante ao Terminal de Saida
 * Paleta de cores: Preto e Amarelo (cores do logo MH Acesso)
 * 
 * ATALHOS:
 * - F1 -> Cartao
 * - F2 -> Mesa  
 * - F3 -> QR Code
 * - Enter -> Confirmar/Buscar
 * - +/= -> Aumentar quantidade
 * - - -> Reduzir quantidade
 * - Del -> Remover item
 * - Ctrl+B -> Bloquear comanda
 * - ESC -> Voltar/Limpar
 */

import { useState, useEffect, useRef } from 'react';
import { 
  ShoppingCart, Clock, Search, Plus, Minus, Trash2, LogIn,
  CreditCard, UtensilsCrossed, QrCode, Wifi, WifiOff,
  AlertCircle, CheckCircle, Lock, Hash, Coffee, Pizza, IceCream,
  Wine, Sandwich, Salad, Cake, Beer, ChevronRight, X, Package, Keyboard,
  RefreshCw, ChevronDown, ChevronUp, User, Timer
} from 'lucide-react';
import { useAuth } from '../../../app/contexts/AuthContext';
import { comandaService, type CartaoEmUso } from '../../atendimento/services/comandaService';
import {
  FeedbackOverlay,
  FeedbackConfig,
  // shared footer
  TerminalFooterAtalhos,
} from './TerminalComponents';

// ============================================
// TIPOS
// ============================================

type TipoOrigem = 'cartao' | 'mesa' | 'qrcode';

interface ProdutoConsumo {
  id: number;
  codigo: string;
  nome: string;
  preco: number;
  quantidade: number;
  categoriaId: number;
}

interface Categoria {
  id: number;
  nome: string;
  icone: string;
  cor: string;
}

interface Produto {
  id: number;
  codigo: string;
  nome: string;
  preco: number;
  categoriaId: number;
}

interface ComandaContexto {
  id: number;
  numero: number;
  tipoOrigem: 'CARTAO' | 'MESA' | 'QRCODE';
  identificador: string;
  horaAbertura: Date;
  status: 'aberta' | 'bloqueada';
}

// ============================================
// DADOS MOCK
// ============================================

const CATEGORIAS_MOCK: Categoria[] = [
  { id: 1, nome: 'Bebidas', icone: 'Coffee', cor: 'amber' },
  { id: 2, nome: 'Lanches', icone: 'Sandwich', cor: 'orange' },
  { id: 3, nome: 'Pizzas', icone: 'Pizza', cor: 'red' },
  { id: 4, nome: 'Saladas', icone: 'Salad', cor: 'green' },
  { id: 5, nome: 'Sobremesas', icone: 'Cake', cor: 'pink' },
  { id: 6, nome: 'Cervejas', icone: 'Beer', cor: 'yellow' },
  { id: 7, nome: 'Vinhos', icone: 'Wine', cor: 'purple' },
  { id: 8, nome: 'Sorvetes', icone: 'IceCream', cor: 'cyan' },
];

const PRODUTOS_MOCK: Produto[] = [
  { id: 1, codigo: 'BEB001', nome: 'Coca-Cola 350ml', preco: 6.00, categoriaId: 1 },
  { id: 2, codigo: 'BEB002', nome: 'Agua Mineral 500ml', preco: 4.00, categoriaId: 1 },
  { id: 3, codigo: 'BEB003', nome: 'Suco Natural 300ml', preco: 8.00, categoriaId: 1 },
  { id: 4, codigo: 'BEB004', nome: 'Cafe Expresso', preco: 5.00, categoriaId: 1 },
  { id: 5, codigo: 'LAN001', nome: 'X-Burger', preco: 18.00, categoriaId: 2 },
  { id: 6, codigo: 'LAN002', nome: 'X-Salada', preco: 20.00, categoriaId: 2 },
  { id: 7, codigo: 'LAN003', nome: 'X-Bacon', preco: 22.00, categoriaId: 2 },
  { id: 8, codigo: 'LAN004', nome: 'Hot Dog', preco: 12.00, categoriaId: 2 },
  { id: 9, codigo: 'PIZ001', nome: 'Pizza Margherita', preco: 45.00, categoriaId: 3 },
  { id: 10, codigo: 'PIZ002', nome: 'Pizza Calabresa', preco: 48.00, categoriaId: 3 },
  { id: 11, codigo: 'PIZ003', nome: 'Pizza 4 Queijos', preco: 52.00, categoriaId: 3 },
  { id: 12, codigo: 'SAL001', nome: 'Salada Caesar', preco: 25.00, categoriaId: 4 },
  { id: 13, codigo: 'SAL002', nome: 'Salada Tropical', preco: 22.00, categoriaId: 4 },
  { id: 14, codigo: 'SOB001', nome: 'Pudim', preco: 12.00, categoriaId: 5 },
  { id: 15, codigo: 'SOB002', nome: 'Petit Gateau', preco: 18.00, categoriaId: 5 },
  { id: 16, codigo: 'CER001', nome: 'Brahma 600ml', preco: 12.00, categoriaId: 6 },
  { id: 17, codigo: 'CER002', nome: 'Heineken Long Neck', preco: 14.00, categoriaId: 6 },
  { id: 18, codigo: 'VIN001', nome: 'Vinho Tinto Taca', preco: 18.00, categoriaId: 7 },
  { id: 19, codigo: 'SOR001', nome: 'Sorvete 2 Bolas', preco: 10.00, categoriaId: 8 },
  { id: 20, codigo: 'SOR002', nome: 'Milkshake', preco: 15.00, categoriaId: 8 },
];

// Contadores mock por tipo
const CONTADORES_MOCK = {
  cartao: 5,
  mesa: 3,
  qrcode: 1,
};

// ============================================
// COMPONENTE: HEADER (Preto/Amarelo)
// ============================================

interface HeaderTerminalProps {
  operador?: string;
  online?: boolean;
}

function HeaderTerminal({ operador, online = true }: HeaderTerminalProps) {
  return (
    <div className="bg-gray-900 text-white px-6 py-4">
      <div className="flex items-center justify-between">
        {/* Titulo e Operador */}
        <div className="flex items-center gap-4">
          <div className="w-12 h-12 bg-amber-500 rounded-xl flex items-center justify-center">
            <LogIn className="w-7 h-7 text-gray-900" />
          </div>
          <div>
            <h1 className="text-2xl font-bold tracking-wide text-amber-400">TERMINAL DE ENTRADA</h1>
            {operador && <p className="text-sm text-gray-400">Operador: {operador}</p>}
          </div>
        </div>

        {/* Status Online */}
        <div className={`flex items-center gap-2 px-4 py-2 rounded-full text-sm font-medium ${
          online 
            ? 'bg-emerald-500 text-white' 
            : 'bg-red-500 text-white'
        }`}>
          <span className={`w-2 h-2 rounded-full ${online ? 'bg-white animate-pulse' : 'bg-white'}`} />
          <span>{online ? 'Online' : 'Offline'}</span>
        </div>
      </div>
    </div>
  );
}

// ============================================
// COMPONENTE: TABS CENTRAIS (Estilo Terminal Saida)
// ============================================

interface TabsCentraisProps {
  tabAtiva: TipoOrigem;
  onTabChange: (tab: TipoOrigem) => void;
  contadores?: { cartao: number; mesa: number; qrcode: number };
}

function TabsCentrais({ tabAtiva, onTabChange, contadores }: TabsCentraisProps) {
  const tabs = [
    { id: 'cartao' as TipoOrigem, label: 'CARTAO', icon: CreditCard, atalho: 'F1' },
    { id: 'mesa' as TipoOrigem, label: 'MESA', icon: UtensilsCrossed, atalho: 'F2' },
    { id: 'qrcode' as TipoOrigem, label: 'QR CODE', icon: QrCode, atalho: 'F3' },
  ];

  return (
    <div className="flex justify-center gap-4 py-6 px-6 bg-white">
      {tabs.map(tab => {
        const Icon = tab.icon;
        const isAtivo = tabAtiva === tab.id;
        const contador = contadores?.[tab.id] || 0;

        return (
          <button
            key={tab.id}
            onClick={() => onTabChange(tab.id)}
            className={`
              relative flex flex-col items-center gap-2 px-8 py-4 rounded-xl
              font-bold text-base transition-all duration-200 min-w-[140px]
              border-2
              ${isAtivo 
                ? 'bg-amber-500 text-gray-900 border-amber-500 shadow-lg' 
                : 'bg-white text-gray-600 border-gray-200 hover:border-amber-300 hover:bg-amber-50'
              }
            `}
          >
            {/* Badge contador */}
            {contador > 0 && (
              <span className={`
                absolute -top-2 -right-2 w-6 h-6 rounded-full text-xs font-bold
                flex items-center justify-center
                ${isAtivo ? 'bg-gray-900 text-amber-400' : 'bg-amber-500 text-gray-900'}
              `}>
                {contador}
              </span>
            )}

            <Icon className="w-8 h-8" />
            <span>{tab.label}</span>
            <kbd className={`
              px-2 py-0.5 text-xs rounded
              ${isAtivo ? 'bg-gray-900/20 text-gray-900' : 'bg-gray-100 text-gray-500'}
            `}>
              [{tab.atalho}]
            </kbd>
          </button>
        );
      })}
    </div>
  );
}

// ============================================
// COMPONENTE: LISTA DE CARTOES EM USO (BLOQUEADOS PELO OPERADOR)
// ============================================

interface ListaCartoesEmUsoProps {
  onCartaoSelecionado: (cartao: CartaoEmUso) => void;
  usuarioId?: number; // ID do operador logado para filtrar
}

function ListaCartoesEmUso({ onCartaoSelecionado, usuarioId }: ListaCartoesEmUsoProps) {
  const [cartoes, setCartoes] = useState<CartaoEmUso[]>([]);
  const [loading, setLoading] = useState(true);
  const [expandido, setExpandido] = useState(true); // Iniciar expandido para melhor UX
  const [buscando, setBuscando] = useState(false);
  const [, setTick] = useState(0);

  // Carregar cartoes ao montar e periodicamente
  useEffect(() => {
    carregarCartoes();

    // Atualizar a cada 5 segundos
    const interval = setInterval(carregarCartoes, 5000);
    return () => clearInterval(interval);
  }, [usuarioId]);

  // Tick para atualizar contador de tempo a cada 60 segundos
  useEffect(() => {
    const interval = setInterval(() => setTick(t => t + 1), 60000);
    return () => clearInterval(interval);
  }, []);

  const carregarCartoes = async () => {
    try {
      setBuscando(true);
      // Passar usuarioId para filtrar apenas os cartões bloqueados por este operador
      const lista = await comandaService.listarCartoesEmUso(usuarioId);
      setCartoes(lista);
    } catch (error) {
      console.error('[ListaCartoesEmUso] Erro ao carregar:', error);
    } finally {
      setLoading(false);
      setBuscando(false);
    }
  };

  // Formatar tempo em uso
  const formatarTempo = (minutos: number): string => {
    if (minutos < 60) {
      return `${Math.floor(minutos)}min`;
    }
    const horas = Math.floor(minutos / 60);
    const mins = Math.floor(minutos % 60);
    return `${horas}h ${mins}min`;
  };

  // Determinar cor baseado no tempo
  const getCorTempo = (minutos: number): string => {
    if (minutos < 30) return 'text-emerald-600 bg-emerald-50';
    if (minutos < 60) return 'text-amber-600 bg-amber-50';
    if (minutos < 120) return 'text-orange-600 bg-orange-50';
    return 'text-red-600 bg-red-50';
  };

  // Calcular tempo em uso em tempo real a partir de horaBloqueio
  const calcularTempoAtual = (horaBloqueio?: string): number => {
    if (!horaBloqueio) return 0;
    const inicio = new Date(horaBloqueio).getTime();
    if (isNaN(inicio)) return 0;
    return Math.floor((Date.now() - inicio) / 60000);
  };

  if (loading) {
    return (
      <div className="mx-6 mb-4">
        <div className="bg-gray-100 rounded-xl p-4 animate-pulse">
          <div className="h-6 bg-gray-200 rounded w-1/3 mb-2"></div>
          <div className="h-4 bg-gray-200 rounded w-1/2"></div>
        </div>
      </div>
    );
  }

  if (cartoes.length === 0) {
    return null; // Nao mostrar se nao houver cartoes em uso
  }

  return (
    <div className="mx-6 mb-4">
      {/* Header colapsavel */}
      <button
        onClick={() => setExpandido(!expandido)}
        className="w-full flex items-center justify-between bg-gradient-to-r from-amber-500 to-amber-600 
                   text-gray-900 rounded-xl px-5 py-4 shadow-md hover:shadow-lg transition-all"
      >
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 bg-gray-900/20 rounded-lg flex items-center justify-center">
            <Lock className="w-5 h-5" />
          </div>
          <div className="text-left">
            <h3 className="font-bold text-lg">Comandas Bloqueadas</h3>
            <p className="text-gray-800/70 text-sm">
              {cartoes.length} cartao{cartoes.length !== 1 ? 'es' : ''} em uso
            </p>
          </div>
        </div>

        <div className="flex items-center gap-3">
          {/* Botao atualizar */}
          <button
            onClick={(e) => { e.stopPropagation(); carregarCartoes(); }}
            disabled={buscando}
            className="p-2 rounded-lg bg-gray-900/10 hover:bg-gray-900/20 transition-colors disabled:opacity-50"
          >
            <RefreshCw className={`w-5 h-5 ${buscando ? 'animate-spin' : ''}`} />
          </button>

          {/* Seta expandir/colapsar */}
          {expandido ? (
            <ChevronUp className="w-6 h-6" />
          ) : (
            <ChevronDown className="w-6 h-6" />
          )}
        </div>
      </button>

      {/* Lista expandida */}
      {expandido && (
        <div className="mt-2 bg-white rounded-xl border border-gray-200 shadow-sm overflow-hidden animate-fade-in">
          {/* Lista de cartoes */}
          <div className="divide-y divide-gray-100 max-h-[300px] overflow-y-auto">
            {cartoes.map((cartao) => (
              <button
                key={cartao.id}
                onClick={() => onCartaoSelecionado(cartao)}
                className="w-full flex items-center gap-4 p-4 hover:bg-amber-50 transition-colors text-left group"
              >
                {/* Icone do cartao */}
                <div className="w-14 h-14 bg-amber-100 rounded-xl flex items-center justify-center flex-shrink-0 
                              group-hover:bg-amber-200 transition-colors">
                  <CreditCard className="w-7 h-7 text-amber-600" />
                </div>

                {/* Info do cartao */}
                <div className="flex-1 min-w-0">
                  <div className="flex items-center gap-2">
                    <span className="text-2xl font-bold text-gray-800 tabular-nums">
                      #{String(cartao.numeroCartao).padStart(3, '0')}
                    </span>
                    <span className="px-2 py-0.5 bg-amber-100 text-amber-700 rounded-full text-xs font-semibold">
                      EM USO
                    </span>
                  </div>

                  {/* Detalhes */}
                  <div className="flex items-center gap-4 mt-1 text-sm text-gray-500">
                    {cartao.bloqueadoPor && (
                      <span className="flex items-center gap-1">
                        <User className="w-3.5 h-3.5" />
                        {cartao.bloqueadoPor}
                      </span>
                    )}
                    {cartao.valorConsumo > 0 && (
                      <span className="font-medium text-gray-700">
                        R$ {cartao.valorConsumo.toFixed(2)}
                      </span>
                    )}
                  </div>
                </div>

                {/* Tempo em uso */}
                <div className={`px-3 py-2 rounded-lg flex items-center gap-2 ${getCorTempo(calcularTempoAtual(cartao.horaBloqueio))}`}>
                  <Timer className="w-4 h-4" />
                  <span className="font-semibold text-sm">
                    {formatarTempo(calcularTempoAtual(cartao.horaBloqueio))}
                  </span>
                </div>

                {/* Seta para indicar clicavel */}
                <ChevronRight className="w-5 h-5 text-gray-300 group-hover:text-amber-500 
                                        group-hover:translate-x-1 transition-all flex-shrink-0" />
              </button>
            ))}
          </div>

          {/* Footer com resumo */}
          <div className="bg-gray-50 px-4 py-3 border-t border-gray-100">
            <div className="flex items-center justify-between text-sm">
              <span className="text-gray-500">
                Total consumo: <span className="font-bold text-gray-800">
                  R$ {cartoes.reduce((acc, c) => acc + (c.valorConsumo || 0), 0).toFixed(2)}
                </span>
              </span>
              <span className="text-gray-400 text-xs">
                Atualizado automaticamente
              </span>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}

// ============================================
// COMPONENTE: INPUT NUMERICO GRANDE
// ============================================

interface InputNumericoGrandeProps {
  value: string;
  onChange: (value: string) => void;
  onSubmit: () => void;
  placeholder?: string;
  maxLength?: number;
  disabled?: boolean;
  focusSignal?: number;
}

function InputNumericoGrande({
  value,
  onChange,
  onSubmit,
  placeholder = '000',
  maxLength = 3,
  disabled = false,
  focusSignal,
}: InputNumericoGrandeProps) {
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    inputRef.current?.focus();
  }, []);

  useEffect(() => {
    if (focusSignal) inputRef.current?.focus();
  }, [focusSignal]);

  return (
    <input
      ref={inputRef}
      type="text"
      inputMode="numeric"
      value={value}
      onChange={(e) => onChange(e.target.value.replace(/\D/g, '').slice(0, maxLength))}
      onKeyDown={(e) => e.key === 'Enter' && onSubmit()}
      placeholder={placeholder}
      disabled={disabled}
      className="
        w-full text-center font-mono
        text-6xl md:text-7xl
        py-8 px-6
        border-4 rounded-2xl
        bg-white
        border-amber-400 focus:border-amber-500
        transition-all duration-200
        focus:outline-none focus:ring-4 focus:ring-amber-200
        disabled:opacity-50
        placeholder:text-gray-300
        tracking-[0.3em]
      "
    />
  );
}

// ============================================
// TELA DE IDENTIFICACAO (Buscar Comanda)
// ============================================

interface TelaIdentificacaoProps {
  tabAtiva: TipoOrigem;
  onTabChange: (tab: TipoOrigem) => void;
  onComandaIdentificada: (c: ComandaContexto) => void;
  onFeedback: (config: FeedbackConfig | null) => void;
  focusSignal?: number;
}

function TelaIdentificacao({ tabAtiva, onTabChange, onComandaIdentificada, onFeedback, focusSignal }: TelaIdentificacaoProps) {
  const { user } = useAuth();
  const [valorInput, setValorInput] = useState('');
  const [loading, setLoading] = useState(false);
  const [cartaoEncontrado, setCartaoEncontrado] = useState<{ numero: number; comandaNumero: number; emUso: boolean } | null>(null);

  // Limpar input ao trocar de tab
  useEffect(() => {
    setValorInput('');
    setCartaoEncontrado(null);
  }, [tabAtiva]);

  const configTab = {
    cartao: { 
      instrucao: 'Digite o numero ou passe o cartao no leitor:',
      placeholder: '000',
      maxLength: 3,
    },
    mesa: { 
      instrucao: 'Digite o numero da mesa:',
      placeholder: '00',
      maxLength: 2,
    },
    qrcode: { 
      instrucao: 'Escaneie o QR Code ou digite o codigo:',
      placeholder: 'ABC123',
      maxLength: 10,
    },
  };

  const config = configTab[tabAtiva];

  const handleBuscar = async () => {
    console.log('[TerminalEntradaHibrido] handleBuscar CHAMADO!');
    console.log('[TerminalEntradaHibrido] valorInput:', valorInput);
    console.log('[TerminalEntradaHibrido] tabAtiva:', tabAtiva);

    if (!valorInput) {
      console.log('[TerminalEntradaHibrido] RETURN: valorInput vazio');
      return;
    }
    setLoading(true);

    try {
      if (tabAtiva === 'cartao') {
        const numero = parseInt(valorInput);
        console.log('[TerminalEntradaHibrido] Consultando cartao:', numero);

        // Consultar o cartao no banco de dados
        const resultado = await comandaService.consultarPorCartao(numero);
        console.log('[TerminalEntradaHibrido] RESULTADO:', resultado);

        // Verificar se o cartao existe
        if (!resultado) {
          console.log('[TerminalEntradaHibrido] >>> CARTAO NAO ENCONTRADO <<<');
          onFeedback({
            tipo: 'erro',
            titulo: 'CARTÃO NÃO ENCONTRADO',
            mensagem: `Cartão #${String(numero).padStart(3, '0')} não está cadastrado no sistema`,
            acoes: [
              { label: 'Tentar outro', onClick: () => { onFeedback(null); setValorInput(''); }, primary: true },
            ],
          });
          setValorInput('');
          return;
        }

        console.log('[TerminalEntradaHibrido] Cartao encontrado! jaLiberada:', resultado.jaLiberada);

        // Guardar dados do cartao
        const comandaNumero = resultado.comanda?.numero || resultado.cartao?.numeroCartao || numero;
        const emUso = !resultado.jaLiberada;

        // Terminal de ENTRADA: mostrar modal com opcoes
        // Se em uso: botao bloquear desabilitado, apenas lancar itens
        // Se disponivel: ambos os botoes ativos
        console.log('[TerminalEntradaHibrido] >>> CARTAO', emUso ? 'EM USO' : 'DISPONIVEL', '<<<');
        setCartaoEncontrado({ numero, comandaNumero, emUso });

      } else {
        // Mesa e QR Code - manter comportamento mock por enquanto
        const comanda: ComandaContexto = {
          id: parseInt(valorInput) || 1,
          numero: parseInt(valorInput) || 1,
          tipoOrigem: tabAtiva === 'mesa' ? 'MESA' : 'QRCODE',
          identificador: tabAtiva === 'mesa' ? `Mesa ${valorInput}` : `QR ${valorInput}`,
          horaAbertura: new Date(Date.now() - Math.random() * 3600000),
          status: 'aberta',
        };
        onComandaIdentificada(comanda);
      }
    } catch (error: any) {
      console.error('[TerminalEntradaHibrido] ERRO:', error);
      onFeedback({
        tipo: 'erro',
        titulo: 'ERRO AO BUSCAR',
        mensagem: error.message || 'Não foi possível buscar a comanda',
        acoes: [
          { label: 'Tentar novamente', onClick: () => { onFeedback(null); setValorInput(''); }, primary: true },
        ],
      });
    } finally {
      setLoading(false);
    }
  };

  // Funcao para bloquear cartao diretamente
  const handleBloquearCartao = async () => {
    if (!cartaoEncontrado || !user?.id) return;

    setLoading(true);
    try {
      console.log('[TerminalEntradaHibrido] Bloqueando cartao:', cartaoEncontrado.numero);
      await comandaService.abrirPorCartao(cartaoEncontrado.numero, user.id);

      const cartaoFormatado = String(cartaoEncontrado.numero).padStart(3, '0');
      onFeedback({
        tipo: 'sucesso',
        titulo: `CARTÃO #${cartaoFormatado} BLOQUEADO`,
        mensagem: 'Cartão entregue ao cliente com sucesso!',
        acoes: [
          { label: 'OK', onClick: () => { 
            onFeedback(null); 
            setValorInput(''); 
            setCartaoEncontrado(null); 
          }, primary: true },
        ],
      });
    } catch (error: any) {
      console.error('[TerminalEntradaHibrido] Erro ao bloquear:', error);
      onFeedback({
        tipo: 'erro',
        titulo: 'ERRO AO BLOQUEAR',
        mensagem: error.message || 'Não foi possível bloquear o cartão',
        acoes: [
          { label: 'Tentar novamente', onClick: () => onFeedback(null), primary: true },
        ],
      });
    } finally {
      setLoading(false);
    }
  };

  // Funcao para ir para pagina de itens
  const handleLancarItens = () => {
    if (!cartaoEncontrado) return;

    const comanda: ComandaContexto = {
      id: cartaoEncontrado.comandaNumero,
      numero: cartaoEncontrado.comandaNumero,
      tipoOrigem: 'CARTAO',
      identificador: `Cartao #${String(cartaoEncontrado.numero).padStart(3, '0')}`,
      horaAbertura: new Date(),
      status: 'aberta',
    };
    setCartaoEncontrado(null);
    onComandaIdentificada(comanda);
  };

  // Funcao para cancelar e voltar
  const handleCancelar = () => {
    setCartaoEncontrado(null);
    setValorInput('');
  };

  // Funcao para selecionar cartao em uso da lista
  const handleCartaoEmUsoSelecionado = (cartao: CartaoEmUso) => {
    const comanda: ComandaContexto = {
      id: cartao.comandaId,
      numero: cartao.comandaId,
      tipoOrigem: 'CARTAO',
      identificador: `Cartao #${String(cartao.numeroCartao).padStart(3, '0')}`,
      horaAbertura: cartao.horaBloqueio ? new Date(cartao.horaBloqueio) : new Date(),
      status: 'bloqueada',
    };
    onComandaIdentificada(comanda);
  };

  return (
    <div className="flex-1 overflow-auto p-6 bg-gray-50">
      <div className="max-w-2xl mx-auto">
        {/* Tabs Centrais */}
        <TabsCentrais 
          tabAtiva={tabAtiva} 
          onTabChange={onTabChange}
          contadores={CONTADORES_MOCK}
        />

        {/* Lista de Cartoes em Uso - mostrar apenas na tab cartao */}
        {tabAtiva === 'cartao' && !cartaoEncontrado && (
          <ListaCartoesEmUso onCartaoSelecionado={handleCartaoEmUsoSelecionado} />
        )}

        {/* Modal de Opcoes quando cartao encontrado */}
        {cartaoEncontrado ? (
          <div className="mt-8 animate-fade-in">
            {/* Card do Cartao Encontrado */}
            <div className={`bg-white rounded-2xl border-2 shadow-lg p-8 mb-6 ${
              cartaoEncontrado.emUso ? 'border-blue-400' : 'border-amber-400'
            }`}>
              <div className="text-center mb-6">
                <div className={`w-20 h-20 rounded-full flex items-center justify-center mx-auto mb-4 ${
                  cartaoEncontrado.emUso ? 'bg-blue-100' : 'bg-amber-100'
                }`}>
                  <CreditCard className={`w-10 h-10 ${
                    cartaoEncontrado.emUso ? 'text-blue-600' : 'text-amber-600'
                  }`} />
                </div>
                <h2 className="text-2xl font-bold text-gray-800">
                  CARTAO #{String(cartaoEncontrado.numero).padStart(3, '0')}
                </h2>
                {cartaoEncontrado.emUso ? (
                  <div className="mt-2">
                    <span className="inline-flex items-center gap-1 px-3 py-1 bg-blue-100 text-blue-700 rounded-full text-sm font-medium">
                      <Lock className="w-4 h-4" />
                      EM USO
                    </span>
                    <p className="text-gray-500 mt-2">Cartao ja bloqueado - Adicione mais itens</p>
                  </div>
                ) : (
                  <div className="mt-2">
                    <span className="inline-flex items-center gap-1 px-3 py-1 bg-emerald-100 text-emerald-700 rounded-full text-sm font-medium">
                      <CheckCircle className="w-4 h-4" />
                      DISPONIVEL
                    </span>
                    <p className="text-gray-500 mt-2">Escolha uma opcao</p>
                  </div>
                )}
              </div>

              {/* Botoes de Opcao */}
              <div className="space-y-4">
                {/* Botao Bloquear Cartao - desabilitado se ja em uso */}
                <button
                  onClick={handleBloquearCartao}
                  disabled={loading || cartaoEncontrado.emUso}
                  className={`
                    w-full py-5 rounded-2xl font-bold text-xl
                    transition-all duration-150
                    flex items-center justify-center gap-3
                    border-2
                    ${cartaoEncontrado.emUso 
                      ? 'bg-gray-100 text-gray-400 border-gray-200 cursor-not-allowed' 
                      : 'bg-amber-500 text-gray-900 border-amber-600 hover:bg-amber-400 active:scale-[0.98] disabled:opacity-50'
                    }
                  `}
                >
                  {loading && !cartaoEncontrado.emUso ? (
                    <div className="w-6 h-6 border-3 border-gray-900/30 border-t-gray-900 rounded-full animate-spin" />
                  ) : (
                    <>
                      <Lock className="w-6 h-6" />
                      <span>{cartaoEncontrado.emUso ? 'JA BLOQUEADO' : 'BLOQUEAR CARTAO'}</span>
                    </>
                  )}
                </button>

                {/* Botao Lancar Itens - sempre ativo */}
                <button
                  onClick={handleLancarItens}
                  disabled={loading}
                  className={`
                    w-full py-5 rounded-2xl font-bold text-xl
                    transition-all duration-150
                    disabled:opacity-50
                    flex items-center justify-center gap-3
                    border-2
                    ${cartaoEncontrado.emUso 
                      ? 'bg-blue-500 text-white border-blue-600 hover:bg-blue-400 active:scale-[0.98]' 
                      : 'bg-white text-gray-800 border-gray-300 hover:bg-gray-50 active:scale-[0.98]'
                    }
                  `}
                >
                  <ShoppingCart className="w-6 h-6" />
                  <span>{cartaoEncontrado.emUso ? 'ADICIONAR ITENS' : 'LANCAR ITENS'}</span>
                </button>

                {/* Botao Cancelar */}
                <button
                  onClick={handleCancelar}
                  disabled={loading}
                  className="
                    w-full py-3 rounded-xl font-medium text-base
                    text-gray-500 
                    hover:text-gray-700 hover:bg-gray-100
                    transition-all duration-150
                    disabled:opacity-50
                  "
                >
                  Cancelar
                </button>
              </div>
            </div>
          </div>
        ) : (
          <>
            {/* Instrucao */}
            <div className="text-center mt-8 mb-6">
              <p className="text-gray-600 text-lg">{config.instrucao}</p>
            </div>

            {/* Input Grande */}
            <div className="mb-8">
              <InputNumericoGrande
                value={valorInput}
                onChange={setValorInput}
                onSubmit={handleBuscar}
                placeholder={config.placeholder}
                maxLength={config.maxLength}
                disabled={loading}
                focusSignal={focusSignal}
              />
            </div>

            {/* Botao de Acao (opcional, Enter ja funciona) */}
            {valorInput && (
              <button
                onClick={handleBuscar}
                disabled={loading}
                className="
                  w-full py-5 rounded-2xl font-bold text-xl
                  bg-amber-500 text-gray-900 
                  hover:bg-amber-400 active:scale-[0.98]
                  transition-all duration-150
                  disabled:opacity-50
                  flex items-center justify-center gap-3
                "
              >
                {loading ? (
                  <div className="w-6 h-6 border-3 border-gray-900/30 border-t-gray-900 rounded-full animate-spin" />
                ) : (
                  <>
                    <Search className="w-6 h-6" />
                    <span>BUSCAR COMANDA</span>
                  </>
                )}
              </button>
            )}
          </>
        )}
      </div>
    </div>
  );
}

// ============================================
// CONTEXTO DA COMANDA (Barra Superior)
// ============================================

function ContextoComanda({ comanda, onTrocar }: { comanda: ComandaContexto; onTrocar: () => void }) {
  const [tempoAberta, setTempoAberta] = useState('');

  useEffect(() => {
    const calcularTempo = () => {
      const diff = Date.now() - comanda.horaAbertura.getTime();
      const horas = Math.floor(diff / 3600000);
      const minutos = Math.floor((diff % 3600000) / 60000);
      setTempoAberta(horas > 0 ? `${horas}h ${minutos}min` : `${minutos}min`);
    };
    calcularTempo();
    const interval = setInterval(calcularTempo, 60000);
    return () => clearInterval(interval);
  }, [comanda.horaAbertura]);

  const IconOrigem = comanda.tipoOrigem === 'CARTAO' ? CreditCard : comanda.tipoOrigem === 'MESA' ? UtensilsCrossed : QrCode;

  return (
    <div className="bg-gray-800 text-white px-6 py-4">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-8">
          {/* Numero da Comanda */}
          <div className="flex items-center gap-3">
            <div className="w-12 h-12 bg-amber-500 rounded-xl flex items-center justify-center">
              <Hash className="w-6 h-6 text-gray-900" />
            </div>
            <div>
              <p className="text-xs text-gray-400 uppercase tracking-wide">Comanda</p>
              <p className="text-2xl font-bold text-amber-400 tabular-nums">#{String(comanda.numero).padStart(4, '0')}</p>
            </div>
          </div>

          {/* Origem */}
          <div className="flex items-center gap-2 px-4 py-2 bg-gray-700 rounded-lg">
            <IconOrigem className="w-5 h-5 text-amber-400" />
            <span className="text-sm font-medium">{comanda.identificador}</span>
          </div>

          {/* Tempo */}
          <div className="flex items-center gap-2 px-4 py-2 bg-gray-700 rounded-lg">
            <Clock className="w-5 h-5 text-gray-400" />
            <span className="text-sm font-medium tabular-nums">{tempoAberta}</span>
          </div>

          {/* Status */}
          <div className={`flex items-center gap-2 px-4 py-2 rounded-lg font-bold ${
            comanda.status === 'aberta' ? 'bg-emerald-500 text-white' : 'bg-amber-500 text-gray-900'
          }`}>
            {comanda.status === 'aberta' ? <CheckCircle className="w-4 h-4" /> : <Lock className="w-4 h-4" />}
            <span className="text-sm uppercase">{comanda.status}</span>
          </div>
        </div>

        {/* Botao Trocar */}
        <button 
          onClick={onTrocar} 
          className="flex items-center gap-2 px-4 py-2 bg-gray-700 hover:bg-gray-600 rounded-lg transition-all"
        >
          <X className="w-4 h-4" />
          <span className="text-sm">Trocar</span>
        </button>
      </div>
    </div>
  );
}

// ============================================
// GRID DE PRODUTOS
// ============================================

function GridProdutos({ categoriaId, onAdicionarProduto }: { categoriaId: number; onAdicionarProduto: (p: Produto) => void }) {
  const produtos = PRODUTOS_MOCK.filter(p => p.categoriaId === categoriaId);

  if (produtos.length === 0) {
    return (
      <div className="flex-1 flex items-center justify-center text-gray-400">
        <p className="text-lg">Nenhum produto nesta categoria</p>
      </div>
    );
  }

  return (
    <div className="grid grid-cols-2 xl:grid-cols-3 gap-4 p-5 content-start">
      {produtos.map(produto => (
        <button
          key={produto.id}
          onClick={() => onAdicionarProduto(produto)}
          className="bg-white rounded-2xl p-5 border-2 border-gray-100 
                     hover:border-amber-400 hover:shadow-lg hover:scale-[1.02]
                     active:scale-[0.98] transition-all duration-150 text-left min-h-[140px]"
        >
          <div className="w-14 h-14 bg-amber-100 rounded-xl mb-3 flex items-center justify-center">
            <Package className="w-7 h-7 text-amber-600" />
          </div>
          <p className="font-semibold text-gray-800 text-lg line-clamp-2 leading-tight">{produto.nome}</p>
          <p className="text-sm text-gray-500 mt-1">{produto.codigo}</p>
          <p className="text-2xl font-bold text-amber-600 mt-3 tabular-nums">R$ {produto.preco.toFixed(2)}</p>
        </button>
      ))}
    </div>
  );
}

// ============================================
// AREA DE PRODUTOS (Categorias + Grid)
// ============================================

function AreaProdutos({ onAdicionarProduto }: { onAdicionarProduto: (p: Produto) => void }) {
  const [categoriaAtiva, setCategoriaAtiva] = useState(CATEGORIAS_MOCK[0].id);

  const getIcone = (nome: string) => {
    switch (nome) {
      case 'Coffee': return Coffee;
      case 'Sandwich': return Sandwich;
      case 'Pizza': return Pizza;
      case 'Salad': return Salad;
      case 'Cake': return Cake;
      case 'Beer': return Beer;
      case 'Wine': return Wine;
      case 'IceCream': return IceCream;
      default: return Package;
    }
  };

  return (
    <div className="flex-1 flex overflow-hidden">
      {/* Lista de Categorias */}
      <div className="w-52 bg-gray-100 border-r border-gray-200 overflow-y-auto">
        {CATEGORIAS_MOCK.map(cat => {
          const Icon = getIcone(cat.icone);
          const isAtiva = categoriaAtiva === cat.id;

          return (
            <button
              key={cat.id}
              onClick={() => setCategoriaAtiva(cat.id)}
              className={`w-full flex items-center gap-4 px-5 py-5 text-left transition-all min-h-[64px]
                ${isAtiva 
                  ? 'bg-white border-r-4 border-amber-500 text-gray-800 shadow-sm' 
                  : 'hover:bg-gray-50 text-gray-600'
                }`}
            >
              <Icon className={`w-6 h-6 ${isAtiva ? 'text-amber-600' : ''}`} />
              <span className="font-semibold text-base">{cat.nome}</span>
              {isAtiva && <ChevronRight className="w-5 h-5 ml-auto text-amber-500" />}
            </button>
          );
        })}
      </div>

      {/* Grid de Produtos */}
      <div className="flex-1 bg-gray-50 overflow-y-auto">
        <GridProdutos categoriaId={categoriaAtiva} onAdicionarProduto={onAdicionarProduto} />
      </div>
    </div>
  );
}

// ============================================
// SIDEBAR DE ITENS LANCADOS
// ============================================

interface SidebarItensProps {
  itens: ProdutoConsumo[];
  itemSelecionadoId: number | null;
  onAlterarQtd: (id: number, delta: number) => void;
  onRemover: (id: number) => void;
  onSelecionar: (id: number) => void;
  onBloquear: () => void;
  loading: boolean;
}

function SidebarItens({ itens, itemSelecionadoId, onAlterarQtd, onRemover, onSelecionar, onBloquear, loading }: SidebarItensProps) {
  const total = itens.reduce((acc, item) => acc + (item.preco * item.quantidade), 0);
  const totalItens = itens.reduce((acc, item) => acc + item.quantidade, 0);

  return (
    <div className="w-96 bg-white border-l-2 border-gray-200 flex flex-col">
      {/* Header */}
      <div className="px-5 py-4 border-b-2 border-gray-200 bg-gray-900">
        <div className="flex items-center justify-between">
          <h3 className="font-bold text-xl text-white">Itens Lancados</h3>
          <span className="text-lg font-semibold text-gray-900 bg-amber-400 px-3 py-1 rounded-full">
            {totalItens} item(s)
          </span>
        </div>
      </div>

      {/* Lista de Itens */}
      <div className="flex-1 overflow-y-auto">
        {itens.length === 0 ? (
          <div className="flex-1 flex items-center justify-center p-8 text-gray-400 text-center h-full">
            <div>
              <ShoppingCart className="w-16 h-16 mx-auto mb-3 opacity-50" />
              <p className="text-lg">Nenhum item lancado</p>
              <p className="text-sm mt-1">Selecione produtos ao lado</p>
            </div>
          </div>
        ) : (
          <div className="divide-y divide-gray-100">
            {itens.map(item => (
              <div 
                key={item.id} 
                onClick={() => onSelecionar(item.id)}
                className={`p-4 cursor-pointer transition-all min-h-[80px] ${
                  itemSelecionadoId === item.id 
                    ? 'bg-amber-50 border-l-4 border-amber-500' 
                    : 'hover:bg-gray-50 border-l-4 border-transparent'
                }`}
              >
                <div className="flex items-start justify-between gap-3">
                  <div className="flex-1 min-w-0">
                    <p className="font-semibold text-gray-800 text-lg truncate">{item.nome}</p>
                    <p className="text-sm text-gray-500">{item.codigo}</p>
                  </div>
                  <button 
                    onClick={(e) => { e.stopPropagation(); onRemover(item.id); }} 
                    className="p-2 text-gray-400 hover:text-red-500 hover:bg-red-50 rounded-lg transition-colors"
                  >
                    <Trash2 className="w-5 h-5" />
                  </button>
                </div>
                <div className="flex items-center justify-between mt-3">
                  <div className="flex items-center gap-2">
                    <button
                      onClick={(e) => { e.stopPropagation(); onAlterarQtd(item.id, -1); }}
                      className="w-10 h-10 flex items-center justify-center rounded-xl bg-gray-100 hover:bg-gray-200 text-xl font-bold active:scale-90 transition-all"
                    >
                      -
                    </button>
                    <span className="w-12 text-center font-bold text-2xl tabular-nums">{item.quantidade}</span>
                    <button
                      onClick={(e) => { e.stopPropagation(); onAlterarQtd(item.id, 1); }}
                      className="w-10 h-10 flex items-center justify-center rounded-xl bg-amber-100 hover:bg-amber-200 text-xl font-bold text-amber-700 active:scale-90 transition-all"
                    >
                      +
                    </button>
                  </div>
                  <p className="font-bold text-xl text-gray-800 tabular-nums">R$ {(item.preco * item.quantidade).toFixed(2)}</p>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {/* Footer com Total e Botao Bloquear */}
      <div className="border-t-2 border-gray-200 p-5 bg-gray-900">
        <div className="flex items-center justify-between mb-5">
          <span className="text-lg text-gray-400 font-semibold">SUBTOTAL</span>
          <span className="text-3xl font-bold text-amber-400 tabular-nums">R$ {total.toFixed(2)}</span>
        </div>

        <button
          onClick={onBloquear}
          disabled={itens.length === 0 || loading}
          className="w-full min-h-[64px] py-4 bg-amber-500 text-gray-900 rounded-2xl font-bold text-xl
                     hover:bg-amber-400 active:scale-[0.98] transition-all disabled:opacity-50 disabled:active:scale-100
                     flex items-center justify-center gap-2"
        >
          <Lock className="w-6 h-6" />
          <span>BLOQUEAR COMANDA</span>
        </button>
      </div>
    </div>
  );
}

// ============================================
// MODO CONSUMO (Tela Principal com Produtos)
// ============================================

interface ModoConsumoProps {
  comanda: ComandaContexto;
  onTrocarComanda: () => void;
  onFeedback: (config: FeedbackConfig) => void;
}

function ModoConsumo({ comanda, onTrocarComanda, onFeedback }: ModoConsumoProps) {
  const [itensLancados, setItensLancados] = useState<ProdutoConsumo[]>([]);
  const [itemSelecionadoId, setItemSelecionadoId] = useState<number | null>(null);
  const [loading, setLoading] = useState(false);

  // Auto-selecionar ultimo item
  useEffect(() => {
    if (itensLancados.length > 0 && !itemSelecionadoId) {
      setItemSelecionadoId(itensLancados[itensLancados.length - 1].id);
    }
  }, [itensLancados, itemSelecionadoId]);

  // Atalhos de teclado
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      const ultimoItem = itensLancados.length > 0 ? itensLancados[itensLancados.length - 1] : null;
      const itemAtual = itemSelecionadoId 
        ? itensLancados.find(i => i.id === itemSelecionadoId) 
        : ultimoItem;

      if ((e.key === '+' || e.key === '=') && itemAtual) {
        e.preventDefault();
        handleAlterarQtd(itemAtual.id, 1);
      } else if (e.key === '-' && itemAtual) {
        e.preventDefault();
        handleAlterarQtd(itemAtual.id, -1);
      } else if (e.key === 'Delete' && itemAtual) {
        e.preventDefault();
        handleRemover(itemAtual.id);
      } else if (e.ctrlKey && e.key.toLowerCase() === 'b') {
        e.preventDefault();
        if (itensLancados.length > 0) {
          handleBloquear();
        }
      } else if (e.key === 'Escape') {
        e.preventDefault();
        onTrocarComanda();
      }
    };

    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [itensLancados, itemSelecionadoId]);

  const handleAdicionarProduto = (produto: Produto) => {
    const existente = itensLancados.find(i => i.id === produto.id);
    if (existente) {
      setItensLancados(itensLancados.map(i => 
        i.id === produto.id ? { ...i, quantidade: i.quantidade + 1 } : i
      ));
    } else {
      setItensLancados([...itensLancados, { ...produto, quantidade: 1 }]);
    }
    setItemSelecionadoId(produto.id);
  };

  const handleAlterarQtd = (id: number, delta: number) => {
    setItensLancados(itensLancados.map(i => {
      if (i.id === id) {
        const novaQtd = i.quantidade + delta;
        return novaQtd > 0 ? { ...i, quantidade: novaQtd } : i;
      }
      return i;
    }).filter(i => i.quantidade > 0));
  };

  const handleRemover = (id: number) => {
    const novaLista = itensLancados.filter(i => i.id !== id);
    setItensLancados(novaLista);
    if (itemSelecionadoId === id) {
      setItemSelecionadoId(novaLista.length > 0 ? novaLista[novaLista.length - 1].id : null);
    }
  };

  const handleBloquear = async () => {
    if (itensLancados.length === 0) return;

    setLoading(true);
    try {
      await new Promise(resolve => setTimeout(resolve, 1000));

      onFeedback({
        tipo: 'sucesso',
        titulo: 'COMANDA BLOQUEADA',
        mensagem: `${itensLancados.length} item(s) | Total: R$ ${itensLancados.reduce((acc, i) => acc + i.preco * i.quantidade, 0).toFixed(2)}`,
        detalhes: comanda.identificador,
      });

      setItensLancados([]);
      setItemSelecionadoId(null);
      onTrocarComanda();
    } catch (error: any) {
      onFeedback({ tipo: 'erro', titulo: 'ERRO', mensagem: error.message });
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="flex-1 flex flex-col bg-gray-100 overflow-hidden">
      <ContextoComanda comanda={comanda} onTrocar={onTrocarComanda} />

      <div className="flex-1 flex overflow-hidden">
        <AreaProdutos onAdicionarProduto={handleAdicionarProduto} />

        <SidebarItens
          itens={itensLancados}
          itemSelecionadoId={itemSelecionadoId}
          onAlterarQtd={handleAlterarQtd}
          onRemover={handleRemover}
          onSelecionar={setItemSelecionadoId}
          onBloquear={handleBloquear}
          loading={loading}
        />
      </div>
    </div>
  );
}

// (removed local FooterAtalhos) use shared TerminalFooterAtalhos from TerminalComponents

// ============================================
// COMPONENTE PRINCIPAL
// ============================================

export function TerminalEntradaHibrido() {
  const { user } = useAuth();
  const [feedback, setFeedback] = useState<FeedbackConfig | null>(null);
  const [tabAtiva, setTabAtiva] = useState<TipoOrigem>('cartao');
  const [comanda, setComanda] = useState<ComandaContexto | null>(null);

  const [filterMode, setFilterMode] = useState<'todos' | 'bloqueadas' | 'liberadas'>('todos');
  const [focusSignal, setFocusSignal] = useState(0);

  // Atalhos globais (Tab para alternar abas, F2/F3 para filtro/foco)
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      // Nao processar se estiver em modo consumo
      if (comanda) return;

      if (e.key === 'Tab') {
        e.preventDefault();
        setTabAtiva(t => t === 'cartao' ? 'mesa' : t === 'mesa' ? 'qrcode' : 'cartao');
      } else if (e.key === 'F2') {
        e.preventDefault();
        setFilterMode(m => m === 'todos' ? 'bloqueadas' : m === 'bloqueadas' ? 'liberadas' : 'todos');
      } else if (e.key === 'F3') {
        e.preventDefault();
        setFocusSignal(s => s + 1);
      } else if (e.key === 'Escape') {
        e.preventDefault();
        if (feedback) {
          setFeedback(null);
        }
      }
    };
    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [feedback, comanda]);

  const handleTrocarComanda = () => {
    setComanda(null);
  };

  return (
    <div className="h-full flex flex-col bg-gray-50">
      {/* Header */}
      <HeaderTerminal operador={user?.fullName || user?.username} />

      {/* Conteudo */}
      {!comanda ? (
        <TelaIdentificacao
          tabAtiva={tabAtiva}
          onTabChange={setTabAtiva}
          onComandaIdentificada={setComanda}
          onFeedback={setFeedback}
          focusSignal={focusSignal}
        />
      ) : (
        <ModoConsumo 
          comanda={comanda} 
          onTrocarComanda={handleTrocarComanda}
          onFeedback={setFeedback} 
        />
      )}

      {/* Feedback Overlay */}
      <FeedbackOverlay config={feedback} onClose={() => setFeedback(null)} />

      {!comanda && (
        <TerminalFooterAtalhos items={[
          { key: 'Tab', label: 'Alternar aba' },
          { key: 'ESC', label: 'Limpar' },
          { key: 'F2', label: filterMode === 'todos' ? 'Filtro: Todos' : filterMode === 'bloqueadas' ? 'Filtro: Bloqueados' : 'Filtro: Liberados' },
          { key: 'F3', label: 'Foco no campo' },
          { key: 'ENTER', label: 'Buscar' },
        ]} />
      )}
    </div>
  );
}
