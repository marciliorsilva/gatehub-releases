/* eslint-disable @typescript-eslint/no-unused-vars, @typescript-eslint/no-explicit-any */
/**
 * Componentes compartilhados para os Terminais
 * Design focado em operacoes de alto fluxo
 */

import { useState, useEffect, useRef, useCallback } from 'react';
import { 
  CreditCard, UtensilsCrossed, QrCode, CheckCircle, XCircle, 
  AlertTriangle, Clock, DollarSign, User, Volume2, VolumeX,
  Delete, CornerDownLeft, LogIn, LogOut
} from 'lucide-react';

// ============================================
// TIPOS
// ============================================

export type TipoOrigem = 'cartao' | 'mesa' | 'qrcode';

export type FilterMode = 'todos' | 'bloqueadas' | 'liberadas';

export type FeedbackType = 'sucesso' | 'erro' | 'alerta' | 'info';

export interface FeedbackConfig {
  tipo: FeedbackType;
  titulo: string;
  mensagem: string;
  detalhes?: string;
  acoes?: { label: string; onClick: () => void; primary?: boolean }[];
}

export interface ResumoComanda {
  numero: number;
  origem: TipoOrigem;
  origemIdentificador: string;
  tempoMinutos: number;
  valorConsumo: number;
  operadorEntrada: string;
  horaEntrada: string;
}

// ============================================
// TABS CENTRAIS
// ============================================

interface TabsCentraisProps {
  tabAtiva: TipoOrigem;
  onTabChange: (tab: TipoOrigem) => void;
  terminal: 'entrada' | 'saida';
  contadores?: { cartao: number; mesa: number; qrcode: number };
}

export function TabsCentrais({ tabAtiva, onTabChange, terminal, contadores }: TabsCentraisProps) {
  // Atalho de teclado F1 para aba cartao
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'F1') {
        e.preventDefault();
        onTabChange('cartao');
      }
    };

    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [onTabChange]);

  const tabs = [
    { 
      id: 'cartao' as TipoOrigem, 
      label: 'CARTÃO',
      icon: CreditCard, 
      atalho: 'F1',
      cor: {
        ativo: 'bg-blue-500 text-white border-blue-500',
        inativo: 'bg-white text-blue-600 border-blue-200 hover:border-blue-400 hover:bg-blue-50'
      }
    },
    {
      id: 'mesa' as TipoOrigem,
      label: 'MESA',
      icon: UtensilsCrossed,
      atalho: 'Tab',
      cor: {
        ativo: 'bg-amber-500 text-white border-amber-500',
        inativo: 'bg-white text-amber-600 border-amber-200 hover:border-amber-400 hover:bg-amber-50'
      }
    },
    {
      id: 'qrcode' as TipoOrigem,
      label: 'QR CODE',
      icon: QrCode,
      atalho: '-',
      cor: {
        ativo: 'bg-violet-500 text-white border-violet-500',
        inativo: 'bg-white text-violet-600 border-violet-200 hover:border-violet-400 hover:bg-violet-50'
      }
    },
  ];

  return (
    <div className="flex justify-center gap-4 py-4">
      {tabs.map((tab) => {
        const isAtivo = tabAtiva === tab.id;
        const Icon = tab.icon;
        const contador = contadores?.[tab.id];

        return (
          <button
            key={tab.id}
            onClick={() => onTabChange(tab.id)}
            className={`
              relative flex flex-col items-center justify-center px-8 py-4 
              rounded-xl border-2 min-w-[160px] transition-all duration-200
              ${isAtivo ? tab.cor.ativo : tab.cor.inativo}
              ${isAtivo ? 'shadow-lg scale-105' : 'hover:shadow-md hover:-translate-y-0.5'}
            `}
          >
            {/* Badge contador */}
            {contador !== undefined && contador > 0 && (
              <span className={`
                absolute -top-2 -right-2 w-6 h-6 rounded-full flex items-center justify-center 
                text-xs font-bold
                ${isAtivo ? 'bg-white text-gray-800' : 'bg-red-500 text-white'}
              `}>
                {contador}
              </span>
            )}

            <Icon className="w-8 h-8 mb-2" />
            <span className="font-bold text-lg">{tab.label}</span>
            <span className={`text-xs mt-1 ${isAtivo ? 'text-white/70' : 'text-gray-400'}`}>
              [{tab.atalho}]
            </span>
          </button>
        );
      })}
    </div>
  );
}

// ============================================
// INPUT NUMERICO GRANDE
// ============================================

interface InputNumericoGrandeProps {
  value: string;
  onChange: (value: string) => void;
  onSubmit: () => void;
  placeholder?: string;
  maxLength?: number;
  autoFocus?: boolean;
  disabled?: boolean;
  corBorda?: string;
  focusSignal?: number;
}

export function InputNumericoGrande({
  value,
  onChange,
  onSubmit,
  placeholder = '000',
  maxLength = 3,
  autoFocus = true,
  disabled = false,
  corBorda = 'border-gray-300 focus:border-primary-500',
  focusSignal,
}: InputNumericoGrandeProps) {
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    if (autoFocus && inputRef.current) {
      inputRef.current.focus();
    }
  }, [autoFocus]);

  useEffect(() => {
    if (focusSignal && focusSignal > 0) {
      inputRef.current?.focus();
    }
  }, [focusSignal]);

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && value.length > 0) {
      e.preventDefault();
      onSubmit();
    }
  };

  // Formatar para exibicao (com zeros a esquerda)
  const valorFormatado = value.padStart(maxLength, '0').slice(-maxLength);

  return (
    <div className="relative">
      <input
        ref={inputRef}
        type="text"
        inputMode="numeric"
        pattern="[0-9]*"
        value={value}
        onChange={(e) => {
          const numerico = e.target.value.replace(/\D/g, '').slice(0, maxLength);
          onChange(numerico);
        }}
        onKeyDown={handleKeyDown}
        disabled={disabled}
        placeholder={placeholder}
        className={`
          w-full text-center font-mono text-6xl font-bold py-6 px-8 
          border-4 rounded-2xl outline-none transition-all
          ${corBorda}
          ${disabled ? 'bg-gray-100 text-gray-400' : 'bg-white text-gray-800'}
          focus:ring-4 focus:ring-primary-100
        `}
        style={{ letterSpacing: '0.3em' }}
      />
      {value.length === 0 && (
        <span className="absolute inset-0 flex items-center justify-center text-6xl font-mono font-bold text-gray-200 pointer-events-none" 
              style={{ letterSpacing: '0.3em' }}>
          {placeholder}
        </span>
      )}
    </div>
  );
}

// ============================================
// TECLADO NUMERICO VIRTUAL
// ============================================

interface TecladoNumericoProps {
  onDigit: (digit: string) => void;
  onBackspace: () => void;
  onClear: () => void;
  onEnter: () => void;
  disabled?: boolean;
  corPrimaria?: string;
}

export function TecladoNumerico({ 
  onDigit, 
  onBackspace, 
  onClear, 
  onEnter,
  disabled = false,
  corPrimaria = 'bg-primary-500 hover:bg-primary-600'
}: TecladoNumericoProps) {
  const teclas = [
    ['1', '2', '3'],
    ['4', '5', '6'],
    ['7', '8', '9'],
    ['backspace', '0', 'clear'],
  ];

  // Atalhos de teclado
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (disabled) return;
      
      if (/^[0-9]$/.test(e.key)) {
        onDigit(e.key);
      } else if (e.key === 'Backspace') {
        onBackspace();
      } else if (e.key === 'Delete' || e.key === 'Escape') {
        onClear();
      }
    };

    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [onDigit, onBackspace, onClear, disabled]);

  return (
    <div className="grid grid-cols-3 gap-3 max-w-xs mx-auto">
      {teclas.flat().map((tecla, i) => {
        if (tecla === 'backspace') {
          return (
            <button
              key={i}
              onClick={onBackspace}
              disabled={disabled}
              className="h-16 bg-gray-100 hover:bg-gray-200 rounded-xl font-bold text-gray-600 
                         flex items-center justify-center transition-all active:scale-95 disabled:opacity-50"
            >
              <Delete className="w-6 h-6" />
            </button>
          );
        }
        if (tecla === 'clear') {
          return (
            <button
              key={i}
              onClick={onClear}
              disabled={disabled}
              className="h-16 bg-red-100 hover:bg-red-200 rounded-xl font-bold text-red-600 
                         flex items-center justify-center transition-all active:scale-95 disabled:opacity-50"
            >
              C
            </button>
          );
        }
        return (
          <button
            key={i}
            onClick={() => onDigit(tecla)}
            disabled={disabled}
            className="h-16 bg-gray-100 hover:bg-gray-200 rounded-xl font-bold text-2xl text-gray-800 
                       transition-all active:scale-95 disabled:opacity-50"
          >
            {tecla}
          </button>
        );
      })}
      
      {/* Botao ENTER grande */}
      <button
        onClick={onEnter}
        disabled={disabled}
        className={`
          col-span-3 h-16 ${corPrimaria} text-white rounded-xl font-bold text-xl
          flex items-center justify-center gap-3 transition-all active:scale-95 disabled:opacity-50
        `}
      >
        <CornerDownLeft className="w-6 h-6" />
        CONFIRMAR [ENTER]
      </button>
    </div>
  );
}

// Footer compartilhado exportado para uso nas telas de terminal
export const TerminalFooterAtalhos = ({ items }: { items?: { key: string; label: string }[] }) => {
  const defaults = items ?? [
    { key: 'F1', label: 'Bloquear' },
    { key: 'F2', label: 'Liberar' },
    { key: 'F3', label: 'Atualizar' },
    { key: 'F4', label: 'Todas' },
    { key: 'F5', label: 'Bloqueada' },
    { key: 'F6', label: 'Liberada' },
  ];

  return (
    <div className="shrink-0 w-full bg-gray-800 border-t border-gray-600 px-6 py-2">
      <div className="flex items-center justify-center gap-6 text-sm text-gray-300 flex-wrap">
        {defaults.map((it) => (
          <span key={it.key} className="flex items-center gap-2">
            <kbd className="px-2 py-0.5 bg-gray-600 text-gray-100 rounded text-xs font-mono border border-gray-500">{it.key}</kbd>
            <span className="whitespace-nowrap">{it.label}</span>
          </span>
        ))}
      </div>
    </div>
  );
};

// ============================================
// FEEDBACK VISUAL (Sucesso/Erro/Alerta)
// ============================================

interface FeedbackOverlayProps {
  config: FeedbackConfig | null;
  onClose: () => void;
  autoClose?: boolean;
  autoCloseDelay?: number;
}

export function FeedbackOverlay({ 
  config, 
  onClose, 
  autoClose = true,
  autoCloseDelay = 2000 
}: FeedbackOverlayProps) {
  useEffect(() => {
    if (!config) return;

    // Auto-close apenas para sucesso
    if (autoClose && config.tipo === 'sucesso') {
      const timer = setTimeout(onClose, autoCloseDelay);
      return () => clearTimeout(timer);
    }

    // Atalhos
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Enter' || e.key === ' ' || e.key === 'Escape') {
        e.preventDefault();
        if (config.acoes?.length) {
          config.acoes[0].onClick();
        } else {
          onClose();
        }
      }
    };

    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [config, onClose, autoClose, autoCloseDelay]);

  if (!config) return null;

  const estilos: Record<FeedbackType, {
    bg: string;
    border: string;
    icon: typeof CheckCircle;
    iconColor: string;
    titleColor: string;
    animation: string;
  }> = {
    sucesso: {
      bg: 'bg-success-50',
      border: 'border-success-200',
      icon: CheckCircle,
      iconColor: 'text-success-500',
      titleColor: 'text-success-800',
      animation: 'animate-scale-in',
    },
    erro: {
      bg: 'bg-error-50',
      border: 'border-error-200',
      icon: XCircle,
      iconColor: 'text-error-500',
      titleColor: 'text-error-800',
      animation: 'animate-shake',
    },
    alerta: {
      bg: 'bg-warning-50',
      border: 'border-warning-200',
      icon: AlertTriangle,
      iconColor: 'text-warning-500',
      titleColor: 'text-warning-800',
      animation: 'animate-pulse-slow',
    },
    info: {
      bg: 'bg-blue-50',
      border: 'border-blue-200',
      icon: CheckCircle,
      iconColor: 'text-blue-500',
      titleColor: 'text-blue-800',
      animation: 'animate-scale-in',
    },
  };

  const estilo = estilos[config.tipo];
  const Icon = estilo.icon;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/30 animate-fade-in">
      <div className={`
        ${estilo.bg} ${estilo.border} ${estilo.animation}
        border-2 rounded-3xl p-12 max-w-md w-full mx-4 shadow-2xl text-center
      `}>
        <Icon className={`w-24 h-24 mx-auto mb-6 ${estilo.iconColor}`} />
        
        <h2 className={`text-2xl font-bold mb-2 ${estilo.titleColor}`}>
          {config.titulo}
        </h2>
        
        <p className="text-gray-600 text-lg mb-2">
          {config.mensagem}
        </p>
        
        {config.detalhes && (
          <p className="text-sm text-gray-500 mb-6">
            {config.detalhes}
          </p>
        )}

        {config.acoes && config.acoes.length > 0 && (
          <div className="flex justify-center gap-4 mt-6">
            {config.acoes.map((acao, i) => (
              <button
                key={i}
                onClick={acao.onClick}
                className={`
                  px-6 py-3 rounded-xl font-bold transition-all
                  ${acao.primary 
                    ? 'bg-gray-800 text-white hover:bg-gray-900' 
                    : 'bg-white text-gray-700 border border-gray-300 hover:bg-gray-50'}
                `}
              >
                {acao.label}
              </button>
            ))}
          </div>
        )}

        {config.tipo === 'sucesso' && autoClose && (
          <p className="text-xs text-gray-400 mt-4">
            Fechando em {autoCloseDelay / 1000}s...
          </p>
        )}
      </div>
    </div>
  );
}

// ============================================
// RESUMO DA COMANDA (para Saida)
// ============================================

interface ResumoComandaCardProps {
  resumo: ResumoComanda;
}

export function ResumoComandaCard({ resumo }: ResumoComandaCardProps) {
  const formatarTempo = (minutos: number) => {
    if (minutos < 60) return `${minutos}min`;
    const h = Math.floor(minutos / 60);
    const m = minutos % 60;
    return `${h}h ${m}min`;
  };

  const formatarValor = (valor: number) => {
    return new Intl.NumberFormat('pt-BR', {
      style: 'currency',
      currency: 'BRL'
    }).format(valor);
  };

  const iconeOrigem = {
    cartao: CreditCard,
    mesa: UtensilsCrossed,
    qrcode: QrCode,
  };
  
  const corOrigem = {
    cartao: 'text-blue-600 bg-blue-50',
    mesa: 'text-amber-600 bg-amber-50',
    qrcode: 'text-violet-600 bg-violet-50',
  };

  const Icon = iconeOrigem[resumo.origem];

  return (
    <div className="bg-gray-50 rounded-2xl border-2 border-gray-200 p-6 mb-6">
      <div className="text-center mb-4">
        <span className="text-sm text-gray-500">RESUMO DA COMANDA</span>
        <h3 className="text-3xl font-bold text-gray-800">
          #{String(resumo.numero).padStart(3, '0')}
        </h3>
      </div>

      <div className="grid grid-cols-3 gap-4">
        {/* Tempo */}
        <div className="bg-white rounded-xl p-4 text-center border border-gray-200">
          <Clock className="w-6 h-6 mx-auto mb-2 text-gray-500" />
          <p className="text-xs text-gray-500 uppercase">Tempo</p>
          <p className="text-xl font-bold text-gray-800">{formatarTempo(resumo.tempoMinutos)}</p>
        </div>

        {/* Consumo */}
        <div className="bg-white rounded-xl p-4 text-center border border-gray-200">
          <DollarSign className="w-6 h-6 mx-auto mb-2 text-success-500" />
          <p className="text-xs text-gray-500 uppercase">Consumo</p>
          <p className="text-xl font-bold text-success-600">{formatarValor(resumo.valorConsumo)}</p>
        </div>

        {/* Entrada */}
        <div className="bg-white rounded-xl p-4 text-center border border-gray-200">
          <User className="w-6 h-6 mx-auto mb-2 text-gray-500" />
          <p className="text-xs text-gray-500 uppercase">Entrada</p>
          <p className="text-sm font-medium text-gray-800">{resumo.operadorEntrada}</p>
          <p className="text-xs text-gray-400">{resumo.horaEntrada}</p>
        </div>
      </div>

      {/* Origem */}
      <div className={`flex items-center justify-center gap-2 mt-4 py-2 rounded-lg ${corOrigem[resumo.origem]}`}>
        <Icon className="w-5 h-5" />
        <span className="font-medium">{resumo.origemIdentificador}</span>
      </div>
    </div>
  );
}

// ============================================
// HEADER DO TERMINAL
// ============================================

interface HeaderTerminalProps {
  tipo: 'entrada' | 'saida';
  operador?: string;
  ultimaAcao?: string;
  online?: boolean;
}

export function HeaderTerminal({ tipo, operador, ultimaAcao, online = true }: HeaderTerminalProps) {
  const config = {
    entrada: {
      cor: 'bg-success-500',
      corClaro: 'bg-success-50',
      texto: 'TERMINAL DE ENTRADA',
      Icone: LogIn,
    },
    saida: {
      cor: 'bg-error-500',
      corClaro: 'bg-error-50',
      texto: 'TERMINAL DE SAÍDA',
      Icone: LogOut,
    },
  };

  const cfg = config[tipo];
  const IconeTerminal = cfg.Icone;

  return (
    <div className={`${cfg.cor} text-white px-6 py-4`}>
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-4">
          <IconeTerminal className="w-8 h-8" />
          <div>
            <h1 className="text-xl font-bold">{cfg.texto}</h1>
            {operador && <p className="text-sm opacity-80">Operador: {operador}</p>}
          </div>
        </div>

        <div className="flex items-center gap-4 text-sm">
          {ultimaAcao && (
            <span className="opacity-80">Última ação: {ultimaAcao}</span>
          )}
          <div className={`flex items-center gap-2 px-3 py-1 rounded-full ${online ? 'bg-white/20' : 'bg-red-600'}`}>
            <span className={`w-2 h-2 rounded-full ${online ? 'bg-green-400 animate-pulse' : 'bg-red-300'}`} />
            <span>{online ? 'Online' : 'Offline'}</span>
          </div>
        </div>
      </div>
    </div>
  );
}

// ============================================
// BOTAO DE ACAO PRINCIPAL
// ============================================

interface BotaoAcaoPrincipalProps {
  tipo: 'entrada' | 'saida';
  onClick: () => void;
  disabled?: boolean;
  loading?: boolean;
  label?: string;
}

export function BotaoAcaoPrincipal({ 
  tipo, 
  onClick, 
  disabled = false, 
  loading = false,
  label
}: BotaoAcaoPrincipalProps) {
  const config = {
    entrada: {
      cor: 'bg-success-500 hover:bg-success-600',
      texto: label || 'ABRIR COMANDA',
      icone: CheckCircle,
    },
    saida: {
      cor: 'bg-error-500 hover:bg-error-600',
      texto: label || 'ENCERRAR COMANDA',
      icone: XCircle,
    },
  };

  const cfg = config[tipo];
  const Icon = cfg.icone;

  return (
    <button
      onClick={onClick}
      disabled={disabled || loading}
      className={`
        w-full py-5 rounded-2xl ${cfg.cor} text-white text-xl font-bold
        flex items-center justify-center gap-3
        transition-all active:scale-98 disabled:opacity-50 disabled:cursor-not-allowed
        shadow-lg hover:shadow-xl
      `}
    >
      {loading ? (
        <div className="w-7 h-7 border-3 border-white/30 border-t-white rounded-full animate-spin" />
      ) : (
        <Icon className="w-7 h-7" />
      )}
      {cfg.texto}
      <span className="text-white/60 text-base ml-2">[ENTER]</span>
    </button>
  );
}


// ============================================
// GRID DE MESAS
// ============================================

export interface MesaGrid {
  numero: number;
  identificador: string;
  status: 'livre' | 'ocupada' | 'reservada' | 'manutencao';
  tempoMinutos?: number;
  valorConsumo?: number;
  setor?: string;
}

interface GridMesasProps {
  mesas: MesaGrid[];
  onMesaClick: (mesa: MesaGrid) => void;
  mesaSelecionada?: number;
  terminal: 'entrada' | 'saida';
  setorAtivo?: string;
  onSetorChange?: (setor: string) => void;
}

export function GridMesas({ 
  mesas, 
  onMesaClick, 
  mesaSelecionada,
  terminal,
  setorAtivo = 'todos',
  onSetorChange
}: GridMesasProps) {
  // Filtrar mesas por terminal
  const mesasFiltradas = terminal === 'saida' 
    ? mesas.filter(m => m.status === 'ocupada') 
    : mesas;

  // Filtrar por setor
  const mesasExibidas = setorAtivo === 'todos' 
    ? mesasFiltradas 
    : mesasFiltradas.filter(m => m.setor === setorAtivo);

  // Setores unicos
  const setores: string[] = ['todos', ...new Set(mesas.map(m => m.setor).filter((s): s is string => !!s))];

  const formatarTempo = (minutos?: number) => {
    if (!minutos) return '';
    if (minutos < 60) return `${minutos}m`;
    return `${Math.floor(minutos / 60)}h${minutos % 60}m`;
  };

  const formatarValor = (valor?: number) => {
    if (!valor) return '';
    return `R$${valor.toFixed(0)}`;
  };

  const corStatus = {
    livre: 'bg-success-100 border-success-300 text-success-800 hover:bg-success-200',
    ocupada: 'bg-warning-100 border-warning-300 text-warning-800 hover:bg-warning-200',
    reservada: 'bg-blue-100 border-blue-300 text-blue-800',
    manutencao: 'bg-gray-200 border-gray-400 text-gray-600 opacity-50 cursor-not-allowed',
  };

  const nivelAlerta = (minutos?: number) => {
    if (!minutos) return 'success';
    if (minutos >= 180) return 'error';
    if (minutos >= 120) return 'warning';
    if (minutos >= 60) return 'warning-light';
    return 'success';
  };

  return (
    <div>
      {/* Filtro de Setores */}
      {onSetorChange && setores.length > 1 && (
        <div className="flex gap-2 mb-4 overflow-x-auto pb-2">
          {setores.map((setor) => (
            <button
              key={setor}
              onClick={() => onSetorChange(setor)}
              className={`
                px-4 py-2 rounded-lg font-medium text-sm whitespace-nowrap transition-all
                ${setorAtivo === setor 
                  ? 'bg-primary-500 text-white' 
                  : 'bg-gray-100 text-gray-600 hover:bg-gray-200'}
              `}
            >
              {setor === 'todos' ? 'Todos' : setor}
            </button>
          ))}
        </div>
      )}

      {/* Legenda */}
      <div className="flex items-center gap-4 mb-4 text-sm">
        <div className="flex items-center gap-1">
          <span className="w-3 h-3 rounded-full bg-success-500" />
          <span className="text-gray-600">Livre</span>
        </div>
        <div className="flex items-center gap-1">
          <span className="w-3 h-3 rounded-full bg-warning-500" />
          <span className="text-gray-600">Ocupada</span>
        </div>
        <div className="flex items-center gap-1">
          <span className="w-3 h-3 rounded-full bg-blue-500" />
          <span className="text-gray-600">Reservada</span>
        </div>
        <div className="flex items-center gap-1">
          <span className="w-3 h-3 rounded-full bg-gray-400" />
          <span className="text-gray-600">Manutenção</span>
        </div>
      </div>

      {/* Grid */}
      {mesasExibidas.length === 0 ? (
        <div className="text-center py-12 text-gray-500">
          <UtensilsCrossed className="w-12 h-12 mx-auto mb-3 text-gray-300" />
          <p>Nenhuma mesa {terminal === 'saida' ? 'ocupada' : 'disponível'}</p>
        </div>
      ) : (
        <div className="grid grid-cols-4 sm:grid-cols-6 md:grid-cols-8 gap-3">
          {mesasExibidas.map((mesa) => {
            const isSelecionada = mesaSelecionada === mesa.numero;
            const isDisabled = mesa.status === 'manutencao' || 
              (terminal === 'entrada' && mesa.status === 'ocupada');

            return (
              <button
                key={mesa.numero}
                onClick={() => !isDisabled && onMesaClick(mesa)}
                disabled={isDisabled}
                className={`
                  relative p-3 rounded-xl border-2 transition-all
                  ${corStatus[mesa.status]}
                  ${isSelecionada ? 'ring-4 ring-primary-500 scale-105' : ''}
                  ${isDisabled ? 'cursor-not-allowed' : 'cursor-pointer active:scale-95'}
                `}
              >
                <div className="text-2xl font-bold">{mesa.numero}</div>
                
                {terminal === 'saida' && mesa.status === 'ocupada' && (
                  <>
                    <div className="text-xs font-medium">{formatarTempo(mesa.tempoMinutos)}</div>
                    <div className="text-xs font-bold">{formatarValor(mesa.valorConsumo)}</div>
                  </>
                )}

                {/* Indicador de alerta */}
                {mesa.status === 'ocupada' && mesa.tempoMinutos && mesa.tempoMinutos >= 60 && (
                  <div className={`
                    absolute -top-1 -right-1 w-3 h-3 rounded-full animate-pulse
                    ${nivelAlerta(mesa.tempoMinutos) === 'error' ? 'bg-error-500' : 'bg-warning-500'}
                  `} />
                )}
              </button>
            );
          })}
        </div>
      )}
    </div>
  );
}
