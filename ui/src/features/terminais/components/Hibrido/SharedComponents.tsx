/**
 * Terminal Híbrido - Componentes Compartilhados
 * Otimizados para UX em restaurantes e padarias
 * 
 * PRINCÍPIOS:
 * - Áreas de toque grandes (mín 48px)
 * - Fontes legíveis à distância
 * - Feedback visual imediato
 * - Tolerante a erros
 */

import { ReactNode, useCallback, useRef } from 'react';
import { AlertCircle, CheckCircle, Loader2, AlertTriangle } from 'lucide-react';
import { vibrateSuccess, vibrateError, UX_CONFIG } from './UXConfig';

// ============================================
// INPUT GRANDE NUMÉRICO
// Otimizado para digitação rápida
// ============================================

interface InputGrandeProps {
  value: string;
  onChange: (value: string) => void;
  onSubmit?: () => void;
  placeholder?: string;
  disabled?: boolean;
  status?: 'normal' | 'sucesso' | 'erro';
  corBorda?: string;
  inputRef?: React.RefObject<HTMLInputElement | null>;
  inputMode?: 'numeric' | 'text';
  maxLength?: number;
}

export function InputGrande({
  value,
  onChange,
  onSubmit,
  placeholder = '000',
  disabled = false,
  status = 'normal',
  corBorda = 'blue',
  inputRef,
  inputMode = 'numeric',
  maxLength = 3,
}: InputGrandeProps) {
  // Cores com alto contraste
  const borderClass = 
    status === 'erro' 
      ? 'border-error-500 focus:border-error-600 ring-error-200' 
      : status === 'sucesso' 
        ? 'border-success-500 focus:border-success-600 ring-success-200' 
        : `border-${corBorda}-400 focus:border-${corBorda}-600 ring-${corBorda}-200`;

  const bgClass = 
    status === 'erro' 
      ? 'bg-error-50' 
      : status === 'sucesso' 
        ? 'bg-success-50' 
        : 'bg-white';

  return (
    <input
      ref={inputRef}
      type="text"
      inputMode={inputMode}
      value={value}
      onChange={(e) => onChange(e.target.value.slice(0, maxLength))}
      onKeyDown={(e) => e.key === 'Enter' && onSubmit?.()}
      placeholder={placeholder}
      disabled={disabled}
      autoComplete="off"
      autoCorrect="off"
      autoCapitalize="off"
      spellCheck={false}
      className={`
        w-full text-center font-mono 
        text-6xl md:text-7xl lg:text-8xl
        py-8 px-6 
        border-4 rounded-3xl 
        ${bgClass} ${borderClass}
        transition-all duration-200
        focus:outline-none focus:ring-4
        disabled:opacity-50 disabled:cursor-not-allowed
        placeholder:text-gray-300
        select-none
        tracking-widest
      `}
    />
  );
}

// ============================================
// BOTÃO DE AÇÃO PRINCIPAL
// Grande, fácil de acertar com pressa
// ============================================

interface BotaoAcaoProps {
  onClick: () => void;
  disabled?: boolean;
  loading?: boolean;
  children: ReactNode;
  variante?: 'success' | 'primary' | 'warning' | 'error';
  tamanho?: 'normal' | 'grande' | 'gigante';
  className?: string;
  atalho?: string;
}

export function BotaoAcao({
  onClick,
  disabled = false,
  loading = false,
  children,
  variante = 'success',
  tamanho = 'normal',
  className = '',
  atalho,
}: BotaoAcaoProps) {
  const lastClickRef = useRef(0);

  // Prevenir cliques duplos acidentais
  const handleClick = useCallback(() => {
    const now = Date.now();
    if (now - lastClickRef.current < 300) return;
    lastClickRef.current = now;
    onClick();
  }, [onClick]);

  const cores = {
    success: 'bg-success-500 hover:bg-success-600 active:bg-success-700 focus:ring-success-300',
    primary: 'bg-primary-500 hover:bg-primary-600 active:bg-primary-700 focus:ring-primary-300',
    warning: 'bg-warning-500 hover:bg-warning-600 active:bg-warning-700 focus:ring-warning-300',
    error: 'bg-error-500 hover:bg-error-600 active:bg-error-700 focus:ring-error-300',
  };

  const tamanhos = {
    normal: 'min-h-[64px] py-5 text-xl',
    grande: 'min-h-[80px] py-6 text-2xl',
    gigante: 'min-h-[96px] py-8 text-3xl',
  };

  return (
    <button
      onClick={handleClick}
      disabled={disabled || loading}
      className={`
        w-full rounded-2xl font-bold text-white
        transition-all duration-150
        flex items-center justify-center gap-4
        ${cores[variante]}
        ${tamanhos[tamanho]}
        active:scale-[0.98]
        focus:outline-none focus:ring-4
        disabled:bg-gray-300 disabled:cursor-not-allowed disabled:active:scale-100
        select-none
        ${className}
      `}
    >
      {loading ? (
        <Loader2 className="w-8 h-8 animate-spin" />
      ) : (
        <>
          {children}
          {atalho && (
            <kbd className="ml-2 px-3 py-1.5 text-sm bg-white/20 rounded-lg font-mono">
              {atalho}
            </kbd>
          )}
        </>
      )}
    </button>
  );
}

// ============================================
// FEEDBACK INLINE
// Mensagem clara e visível
// ============================================

interface FeedbackInlineProps {
  tipo: 'sucesso' | 'erro' | 'alerta' | 'info';
  texto: string;
  subtexto?: string;
}

export function FeedbackInline({ tipo, texto, subtexto }: FeedbackInlineProps) {
  const config = {
    sucesso: {
      icon: CheckCircle,
      bg: 'bg-success-100',
      border: 'border-success-300',
      text: 'text-success-800',
    },
    erro: {
      icon: AlertCircle,
      bg: 'bg-error-100',
      border: 'border-error-300',
      text: 'text-error-800',
    },
    alerta: {
      icon: AlertTriangle,
      bg: 'bg-warning-100',
      border: 'border-warning-300',
      text: 'text-warning-800',
    },
    info: {
      icon: AlertCircle,
      bg: 'bg-primary-100',
      border: 'border-primary-300',
      text: 'text-primary-800',
    },
  };

  const cfg = config[tipo];
  const Icon = cfg.icon;

  return (
    <div className={`
      flex items-center gap-4 py-4 px-6 rounded-2xl border-2
      animate-fade-in ${cfg.bg} ${cfg.border} ${cfg.text}
    `}>
      <Icon className="w-8 h-8 shrink-0" />
      <div className="flex-1 min-w-0">
        <p className="font-bold text-lg">{texto}</p>
        {subtexto && <p className="text-sm opacity-80">{subtexto}</p>}
      </div>
    </div>
  );
}

// ============================================
// SELETOR DE TIPO (BOTÕES GRANDES)
// Fácil de tocar mesmo com pressa
// ============================================

interface OpcaoTipo<T> {
  id: T;
  label: string;
  icon: React.ComponentType<{ className?: string }>;
  cor: string;
  atalho?: string;
}

interface SeletorTipoProps<T extends string> {
  opcoes: OpcaoTipo<T>[];
  selecionado: T;
  onChange: (id: T) => void;
  layout?: 'horizontal' | 'grid';
}

export function SeletorTipo<T extends string>({
  opcoes,
  selecionado,
  onChange,
  layout = 'horizontal',
}: SeletorTipoProps<T>) {
  const containerClass = layout === 'grid' 
    ? 'grid grid-cols-4 gap-3' 
    : 'flex justify-center gap-4 flex-wrap';

  return (
    <div className={containerClass}>
      {opcoes.map(opcao => {
        const Icon = opcao.icon;
        const isAtivo = selecionado === opcao.id;

        return (
          <button
            key={opcao.id}
            onClick={() => onChange(opcao.id)}
            className={`
              flex items-center gap-3 
              ${layout === 'grid' ? 'flex-col gap-2 px-3 py-4 min-h-[80px]' : 'px-8 py-5 min-h-[64px]'}
              rounded-2xl font-bold transition-all duration-150
              active:scale-95
              select-none
              ${isAtivo 
                ? `bg-${opcao.cor}-500 text-white shadow-lg ring-4 ring-${opcao.cor}-200` 
                : `bg-white text-${opcao.cor}-700 border-3 border-${opcao.cor}-200 hover:border-${opcao.cor}-400 hover:bg-${opcao.cor}-50`
              }
            `}
          >
            <Icon className={`${layout === 'grid' ? 'w-8 h-8' : 'w-7 h-7'}`} />
            <span className={`${layout === 'grid' ? 'text-sm' : 'text-lg'}`}>{opcao.label}</span>
            {opcao.atalho && !isAtivo && layout !== 'grid' && (
              <kbd className="ml-1 px-2 py-1 text-xs bg-gray-100 rounded font-mono">
                {opcao.atalho}
              </kbd>
            )}
          </button>
        );
      })}
    </div>
  );
}

// ============================================
// CARD INFORMATIVO
// Para telas de identificação
// ============================================

interface CardInfoProps {
  titulo: string;
  subtitulo?: string;
  icon: React.ComponentType<{ className?: string }>;
  children: ReactNode;
  cor?: string;
}

export function CardInfo({
  titulo,
  subtitulo,
  icon: Icon,
  children,
  cor = 'primary',
}: CardInfoProps) {
  return (
    <div className={`bg-white rounded-3xl border-2 border-${cor}-200 p-8 shadow-xl`}>
      <div className="text-center mb-8">
        <div className={`w-20 h-20 bg-${cor}-100 rounded-2xl flex items-center justify-center mx-auto mb-4`}>
          <Icon className={`w-10 h-10 text-${cor}-600`} />
        </div>
        <h2 className="text-3xl font-bold text-gray-800">{titulo}</h2>
        {subtitulo && <p className="text-lg text-gray-500 mt-2">{subtitulo}</p>}
      </div>
      {children}
    </div>
  );
}

// ============================================
// DISPLAY DE NÚMERO GRANDE
// Para exibir valores/quantidades
// ============================================

interface NumeroGrandeProps {
  valor: string | number;
  prefixo?: string;
  sufixo?: string;
  cor?: 'default' | 'success' | 'error' | 'primary';
  tamanho?: 'md' | 'lg' | 'xl';
}

export function NumeroGrande({
  valor,
  prefixo,
  sufixo,
  cor = 'default',
  tamanho = 'lg',
}: NumeroGrandeProps) {
  const cores = {
    default: 'text-gray-800',
    success: 'text-success-600',
    error: 'text-error-600',
    primary: 'text-primary-600',
  };

  const tamanhos = {
    md: 'text-2xl',
    lg: 'text-4xl',
    xl: 'text-6xl',
  };

  return (
    <span className={`font-mono font-bold tabular-nums ${cores[cor]} ${tamanhos[tamanho]}`}>
      {prefixo}
      {valor}
      {sufixo}
    </span>
  );
}

// ============================================
// BOTÃO DE QUANTIDADE (+/-)
// Área de toque grande
// ============================================

interface BotaoQuantidadeProps {
  tipo: 'mais' | 'menos';
  onClick: () => void;
  disabled?: boolean;
}

export function BotaoQuantidade({ tipo, onClick, disabled }: BotaoQuantidadeProps) {
  return (
    <button
      onClick={onClick}
      disabled={disabled}
      className={`
        w-12 h-12 
        flex items-center justify-center 
        rounded-xl 
        text-2xl font-bold
        transition-all duration-150
        active:scale-90
        select-none
        ${tipo === 'mais' 
          ? 'bg-success-100 text-success-700 hover:bg-success-200' 
          : 'bg-gray-100 text-gray-700 hover:bg-gray-200'
        }
        disabled:opacity-50 disabled:cursor-not-allowed
      `}
    >
      {tipo === 'mais' ? '+' : '?'}
    </button>
  );
}

// ============================================
// INDICADOR DE STATUS
// Visual claro do estado da comanda
// ============================================

interface StatusIndicatorProps {
  status: 'aberta' | 'bloqueada' | 'fechada';
  tamanho?: 'sm' | 'md' | 'lg';
}

export function StatusIndicator({ status, tamanho = 'md' }: StatusIndicatorProps) {
  const config = {
    aberta: { bg: 'bg-success-500', text: 'ABERTA', icon: '?' },
    bloqueada: { bg: 'bg-warning-500', text: 'BLOQUEADA', icon: '?' },
    fechada: { bg: 'bg-gray-500', text: 'FECHADA', icon: '?' },
  };

  const tamanhos = {
    sm: 'px-2 py-1 text-xs',
    md: 'px-3 py-1.5 text-sm',
    lg: 'px-4 py-2 text-base',
  };

  const cfg = config[status];

  return (
    <span className={`
      inline-flex items-center gap-2 
      ${cfg.bg} text-white 
      ${tamanhos[tamanho]}
      rounded-full font-bold
      select-none
    `}>
      <span className="animate-pulse">{cfg.icon}</span>
      {cfg.text}
    </span>
  );
}
