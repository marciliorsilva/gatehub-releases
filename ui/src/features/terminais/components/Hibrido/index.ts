/**
 * Terminal Híbrido - Barrel Export
 * Exporta todos os componentes do terminal híbrido
 */

// Componente principal
export { TerminalHibrido, default } from './TerminalHibrido';

// Context e tipos
export { 
  TerminalProvider, 
  useTerminal,
  type ModoOperacao,
  type TipoOrigem,
  type TipoOrigemConsumo,
  type StatusComanda,
  type ComandaContexto,
  type ItemComanda,
  type Produto,
  type Categoria,
} from './ComandaContext';

// Toast System
export {
  ToastProvider,
  useToast,
  type Toast,
  type ToastType,
} from './ToastSystem';

// Validações
export {
  validarLancamentoProduto,
  validarBloqueioComanda,
  validarNumeroCartao,
  validarNumeroMesa,
  validarCodigoQR,
  interpretarErroBackend,
  ERROS,
  type ValidacaoResultado,
} from './Validations';

// UX Config
export {
  UX_CONFIG,
  UX_CLASSES,
  soundManager,
  formatCurrency,
  formatCardNumber,
  formatElapsedTime,
  formatCurrentTime,
  vibrate,
  vibrateSuccess,
  vibrateError,
  createClickGuard,
  withClickGuard,
} from './UXConfig';

// Hook de atalhos
export { useKeyboardShortcuts, ATALHOS } from './useKeyboardShortcuts';

// Layout
export { TerminalLayout, TerminalHeader, TerminalFooter } from './TerminalLayout';

// Componentes de modo
export { ConsumptionMode } from './ConsumptionMode';

// Componentes legados (mantidos para compatibilidade)
// export { ModeSwitcher } from './ModeSwitcher';
// export { AccessMode } from './AccessMode';

// Componentes compartilhados
export { 
  InputGrande, 
  BotaoAcao, 
  FeedbackInline, 
  SeletorTipo, 
  CardInfo,
  NumeroGrande,
  BotaoQuantidade,
  StatusIndicator,
} from './SharedComponents';
