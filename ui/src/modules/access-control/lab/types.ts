// =============================================================================
// Lab Mode — Tipos TypeScript
// Espelha os tipos C# de comandasXml.Services.AccessControl.Lab
// =============================================================================

export type TraceDirection = 'Send' | 'Receive' | 'Internal';
export type TraceProtocol  = 'UDP'  | 'TCP1'    | 'TCP2' | 'None';

export interface TraceEvent {
  id:           number;
  timestamp:    string;        // ISO 8601
  direction:    TraceDirection;
  protocol:     TraceProtocol;
  payloadHex:   string;        // "55 AA 03 06 02 00..."
  payloadText:  string;        // texto seguro (bytes imprimíveis + '.')
  payloadSize:  number;
  durationMs?:  number | null;
  operation:    string;        // "GetStatus", "Relay1_TurnOn", "StatusResponse"...
  success:      boolean;
  errorMessage?: string | null;
  endpoint:     string;        // "192.168.1.100:2000"
  /** Status de acesso gravado pelo backend no momento em que o evento foi processado */
  accessStatus?: string | null;
}

export interface TraceEventsResult {
  isEnabled:  boolean;
  totalCount: number;
  maxEvents:  number;
  events:     TraceEvent[];
}

export interface LabStatus {
  enabled:    boolean;
  eventCount: number;
  maxEvents:  number;
}

// ── Evento de negócio: comanda lida pelo leitor ───────────────────────────────

export interface ComandaEvent {
  /** ID único no frontend (ex: "cmd-42") */
  id:            string;
  /** ID do TraceEvent de origem (evita reprocessamento) */
  traceEventId:  number;
  /** ISO 8601 — copiado do TraceEvent */
  timestamp:     string;
  /** Número da comanda extraído do payload (ex: "031") */
  comanda:       string;
  /** Mensagem de negócio exibida ao usuário */
  message:       string;
  /** Canal TCP onde a leitura chegou */
  protocol:      TraceProtocol;
  /** Endpoint de origem (IP:porta) */
  endpoint:      string;
  /** Status de acesso gravado no backend: "LIBERADA" | "BLOQUEADA" | null */
  accessStatus?: string | null;
}

// ── Entidade Controladora (estado em memória no frontend) ─────────────────────

export interface Controladora {
  id: string;
  descricao: string;
  ipAddress: string;
  udpPort: number;
  tcp1Port: number;
  tcp2Port: number;
  tipoLeitora: string;
  tipoAcesso: string;
  relayAcesso: string;
  relayRetroAcesso: string;
  tempoRelay: number;
}

// ── Servidor persistente (conectar_hold_watch) ────────────────────────────────

export interface ConnectionParams {
  ipAddress: string;
  udpPort:   number;
  tcp1Port:  number;
  tcp2Port:  number;
}

export interface ServerStatus {
  running:        boolean;
  connectedAt?:   string | null;  // ISO 8601
  keepAliveCount: number;
  eventCount:     number;
  ipAddress?:     string | null;
  udpPort:        number;
  tcp1Port:       number;
  tcp2Port:       number;
  lastError?:     string | null;
}

// ── Evento do monitor de XML (sistema de caixa) ───────────────────────────────

export interface XmlServerEvent {
  /** Identificador sequencial em memória */
  id:           number;
  /** ISO 8601 — data/hora UTC do processamento */
  timestamp:    string;
  /** Nome do arquivo XML processado */
  fileName:     string;
  /** Número da comanda (ID_COMANDA) */
  comandaId:    string;
  /** Valor bruto do campo EVENTO ("C", "L", etc.) */
  evento:       string;
  /** Texto legível: "bloqueada", "liberada", "desconhecido" ou "erro" */
  eventoText:   string;
  /** Mensagem de negócio para exibição */
  message:      string;
  /** True se o arquivo foi processado e excluído com sucesso */
  success:      boolean;
  /** Mensagem de erro, se success=false */
  errorMessage?: string | null;
}

export interface XmlEventsResult {
  events:       XmlServerEvent[];
  monitorActive: boolean;
  folderPath:   string | null;
}

// ── Resultado de diagnóstico da placa SEC ─────────────────────────────────────

export interface BoardStatusResult {
  success:       boolean;
  errorMessage?: string | null;
  readAt:        string;             // ISO 8601

  // TCP
  tcp1Connected: boolean;
  tcp2Connected: boolean;

  // Relés
  relay1On:            boolean;
  relay1Timed:         boolean;
  relay1RemainingTime: number | null;
  relay2On:            boolean;
  relay2Timed:         boolean;
  relay2RemainingTime: number | null;

  // LEDs
  led0On: boolean;
  led1On: boolean;
  led2On: boolean;
  led3On: boolean;

  // Entradas (null = não informado)
  button1Active: boolean | null;
  button2Active: boolean | null;
  button3Active: boolean | null;
  button4Active: boolean | null;
  button5Active: boolean | null;
  button6Active: boolean | null;

  // Técnico
  tcpRequestHex:  string;
  tcpResponseHex: string;
  ioRequestHex:   string;
  ioResponseHex:  string;
}
