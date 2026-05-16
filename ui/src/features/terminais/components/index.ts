/**
 * Terminais - Exportacoes
 * Novos componentes com design UX otimizado
 */

// Componentes compartilhados
export {
  TabsCentrais,
  HeaderTerminal,
  InputNumericoGrande,
  TecladoNumerico,
  BotaoAcaoPrincipal,
  GridMesas,
  FeedbackOverlay,
  ResumoComandaCard,
} from './TerminalComponents';

// Tipos
export type {
  TipoOrigem,
  FeedbackType,
  FeedbackConfig,
  ResumoComanda,
  MesaGrid,
} from './TerminalComponents';

// Terminais principais
export { TerminalEntradaHibrido } from './TerminalEntradaHibrido';

// Terminal Híbrido Modular (Nova Implementação)
export { TerminalHibrido } from './Hibrido';
export * from './Hibrido';
