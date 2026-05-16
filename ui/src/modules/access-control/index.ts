// =============================================================================
// Módulo: AccessControl
// Ponto de entrada público do módulo — exporta apenas o necessário
// para eventual integração futura ao roteador principal.
// =============================================================================

// Páginas (não integradas ao router principal ainda)
export { TurnstileControllersPage } from './pages/TurnstileControllersPage';
export { TurnstileConfigPage } from './pages/TurnstileConfigPage';
export { TurnstileDiagnosticsPage } from './pages/TurnstileDiagnosticsPage';

// Componentes reutilizáveis
export { ConnectionStatusBadge } from './components/ConnectionStatusBadge';
export { StatusPanel } from './components/StatusPanel';

// Service
export { accessControlService } from './services/accessControlService';

// Types
export type {
  TurnstileConfig,
  TurnstileStatus,
  ConnectionTestResult,
  CommandResult,
  DiagnosticsReport,
  TurnstileCommandPayload,
} from './types';
