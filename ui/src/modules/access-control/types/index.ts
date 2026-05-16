// =============================================================================
// Módulo: AccessControl — Tipos TypeScript
// Espelha os models C# do backend (src/Core/Models/AccessControl)
// =============================================================================

// ---------------------------------------------------------------------------
// Enums
// ---------------------------------------------------------------------------

export type RelayAction = 'on' | 'off' | 'timed';
export type LedAction = 'on' | 'off' | 'blink';
export type CommandType = 'relay' | 'led' | 'display';

export type TurnstileConnectionState =
  | 'Disconnected'
  | 'UdpOnly'
  | 'Tcp1Connected'
  | 'Tcp2Connected'
  | 'FullyConnected';

// ---------------------------------------------------------------------------
// Configuração da controladora
// ---------------------------------------------------------------------------

export interface TurnstileConfig {
  id: number;
  name: string;
  description?: string | null;
  ipAddress: string;
  udpPort: number;
  tcp1Port: number;
  tcp2Port: number;
  deviceAddress: number;
  udpTimeoutMs: number;
  tcpTimeoutMs: number;
  keepAliveIntervalMs: number;
  enabled: boolean;
  createdAt?: string;
  updatedAt?: string | null;
}

/** Defaults para nova configuração de controladora */
export const defaultTurnstileConfig: Omit<TurnstileConfig, 'id' | 'createdAt'> = {
  name: '',
  description: null,
  ipAddress: '',
  udpPort: 2000,
  tcp1Port: 2000,
  tcp2Port: 2001,
  deviceAddress: 1,
  udpTimeoutMs: 3000,
  tcpTimeoutMs: 5000,
  keepAliveIntervalMs: 10000,
  enabled: true,
};

// ---------------------------------------------------------------------------
// Status da controladora
// ---------------------------------------------------------------------------

export interface TurnstileStatus {
  isValid: boolean;
  readAt: string;
  /** Código de função da resposta: 0x00=verify, 0x02=monitor, 0x03=IO */
  funcao: number;
  relay1Active: boolean;
  relay2Active: boolean;
  led1On: boolean;
  led2On: boolean;
  led3On: boolean;
  button1Pressed: boolean;
  button2Pressed: boolean;
  tcp1Connected: boolean;
  tcp2Connected: boolean;
  /** funcao 0x02 — monitor: serial/RB/RG6 (lógica invertida na placa) */
  ser1Ativo?: boolean | null;
  ser2Ativo?: boolean | null;
  rb0Ativo?: boolean | null;
  rb1Ativo?: boolean | null;
  rb2Ativo?: boolean | null;
  rb3Ativo?: boolean | null;
  rg6Ativo?: boolean | null;
  /** Temporização dos relés em ticks de hardware (funcao 0x02) */
  tempoRele1?: number | null;
  tempoRele2?: number | null;
  /** funcao 0x03 — IO: portas H, E, G */
  h2Ativo?: boolean | null;
  h3Ativo?: boolean | null;
  e0Ativo?: boolean | null;
  e1Ativo?: boolean | null;
  g4Ativo?: boolean | null;
  g5Ativo?: boolean | null;
  firmwareVersion?: string | null;
  temperatureCelsius?: number | null;
  errorMessage?: string | null;
  rawHex?: string | null;
  summary: string;
}

// ---------------------------------------------------------------------------
// Resultado de teste de conexão
// ---------------------------------------------------------------------------

export interface ConnectionTestResult {
  success: boolean;
  state: TurnstileConnectionState;
  udpReachable: boolean;
  tcp1Reachable: boolean;
  tcp2Reachable: boolean;
  udpLatencyMs?: number | null;
  message: string;
  errorDetails?: string | null;
  statusSnapshot?: TurnstileStatus | null;
  testedAt: string;
}

// ---------------------------------------------------------------------------
// Resultado de comando
// ---------------------------------------------------------------------------

export interface CommandResult {
  success: boolean;
  commandType: string;
  commandDescription: string;
  ackReceived: boolean;
  ackHex?: string | null;
  latencyMs?: number | null;
  message: string;
  errorDetails?: string | null;
  executedAt: string;
}

// ---------------------------------------------------------------------------
// Diagnóstico
// ---------------------------------------------------------------------------

export interface DiagnosticsReport {
  udpReachable: boolean;
  udpLatencyMs?: number | null;
  tcp1Reachable: boolean;
  tcp2Reachable: boolean;
  isFullyOperational: boolean;
  connectionTestMessage: string;
  durationMs: number;
  startedAt: string;
  finishedAt: string;
  summary: string;
  statusSnapshot?: TurnstileStatus | null;
}

// ---------------------------------------------------------------------------
// Payloads de comando
// ---------------------------------------------------------------------------

export interface RelayCommandPayload {
  commandType: 'relay';
  target: 1 | 2;
  action: RelayAction;
  /** Duração para action='timed' em ticks de hardware (0-255). Unidade exata depende do firmware. */
  durationTicks?: number;
}

export interface LedCommandPayload {
  commandType: 'led';
  target: 2 | 3;
  action: LedAction;
}

export interface DisplayCommandPayload {
  commandType: 'display';
  text: string;
}

export type TurnstileCommandPayload =
  | RelayCommandPayload
  | LedCommandPayload
  | DisplayCommandPayload;
